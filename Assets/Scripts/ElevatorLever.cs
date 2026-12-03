using UnityEngine;
using UnityEngine.InputSystem;

// A lever that calls an Elevator to the end it stands at. The player uses it by looking at it from
// close by and pressing Interact. If the lift is at the other end, the lever is pulled and the lift
// comes; the lever swings back once the lift has arrived. If the lift is already at this end, the
// contraption is blocked. Which end the lever is at is worked out from its height.
//
// The lever turns around its own pivot, which should be at the base of the handle.
[RequireComponent(typeof(MeshRenderer))]
public class ElevatorLever : MonoBehaviour
{
	[SerializeField] Elevator elevator;

	[Header("Use")]
	[Tooltip("How close the player's camera has to be to the lever, in metres.")]
	[SerializeField, Min(0f)] float useDistance = 2.5f;
	[Tooltip("How far around the lever the player can aim and still use it, in metres. Makes a thin handle easier to aim at.")]
	[SerializeField, Min(0f)] float aimMargin = 0.25f;

	[Header("Pull")]
	[Tooltip("Degrees added to the lever's X rotation (as shown in the Inspector) when it is pulled. Flip the sign if it swings the wrong way.")]
	[SerializeField] float pullAngle = -72f;
	[Tooltip("Seconds the lever takes to swing down, and to swing back.")]
	[SerializeField, Min(0.01f)] float pullDuration = 0.4f;

	Renderer _renderer;
	InputAction _interact;
	Quaternion _restRotation;
	Quaternion _pulledRotation;
	bool _pulled;   // pulled and waiting for the lift to arrive
	float _pull;    // 0 = at rest, 1 = fully pulled

	void Awake()
	{
		if (elevator == null)
		{
			Debug.LogError("ElevatorLever: no elevator assigned.", this);
			enabled = false;
			return;
		}

		_renderer = GetComponent<Renderer>();
		_interact = InputSystem.actions["Interact"];
		_restRotation = transform.localRotation;
		Vector3 euler = transform.localEulerAngles;
		_pulledRotation = Quaternion.Euler(euler.x + pullAngle, euler.y, euler.z);
	}

	void Update()
	{
		if (!GameState.InputBlocked && !Player._isRespawning && _interact.WasPressedThisFrame() && IsPlayerAimingAtLever())
			Use();

		// Swing back once the lift has arrived.
		if (_pulled && !elevator.IsBusy)
			_pulled = false;

		// Only touch the transform while the lever is actually moving, since it may have a collider.
		float target = _pulled ? 1f : 0f;
		if (_pull != target)
		{
			_pull = Mathf.MoveTowards(_pull, target, Time.deltaTime / pullDuration);
			transform.localRotation = Quaternion.Slerp(_restRotation, _pulledRotation, Mathf.SmoothStep(0f, 1f, _pull));
		}
	}

	void Use()
	{
		switch (elevator.CallTo(transform.position))
		{
			case Elevator.CallResult.Coming:
				_pulled = true;
				break;

			case Elevator.CallResult.AlreadyHere:
				// Placeholder until there is a dialog box to show this in.
				Debug.Log("Contraption blocked: the lift is already here.", this);
				break;

			// Busy: the lift is already on the move, so the lever does nothing.
		}
	}

	// True if the player's camera is close to the lever and aiming at it (or just next to it).
	bool IsPlayerAimingAtLever()
	{
		// The camera belongs to the player, which is spawned after the scene loads.
		Camera camera = Camera.main;
		if (camera == null)
			return false;

		Bounds bounds = _renderer.bounds;
		bounds.Expand(aimMargin * 2f);
		Ray aim = new Ray(camera.transform.position, camera.transform.forward);
		return bounds.IntersectRay(aim, out float distance) && distance <= useDistance;
	}
}
