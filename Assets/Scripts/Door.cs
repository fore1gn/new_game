using UnityEngine;
using UnityEngine.InputSystem;
using KinematicCharacterController;

// A hinged door. The player opens it by looking at it from close by and pressing Interact, and
// closes it the same way. Pressing Interact while the door is swinging sends it back.
//
// Put this on the door itself. The door's pivot (its origin) must be on the hinge line. The door
// turns around whichever of its own axes points most nearly straight up, so it doesn't matter which
// way up the model was exported (models from Blender usually have Z pointing up). Select the door
// to see the hinge line it will use. Children, such as hinges or a handle, swing with the door.
//
// Adding this component also adds a PhysicsMover and a kinematic Rigidbody. The PhysicsMover makes
// the door push the player out of the way, so it doesn't swing through them.
[RequireComponent(typeof(PhysicsMover))]
public class Door : MonoBehaviour, IMoverController
{
	[Header("Use")]
	[Tooltip("How close the player's camera has to be to the door, in metres.")]
	[SerializeField, Min(0f)] float useDistance = 2.5f;

	[Header("Swing")]
	[Tooltip("Degrees the door turns around its hinge when it opens. Positive turns it clockwise seen from above. Flip the sign if it swings the wrong way.")]
	[SerializeField] float openAngle = 83.506f;
	[Tooltip("Seconds the door takes to open, and to close.")]
	[SerializeField, Min(0.01f)] float swingDuration = 1f;

	Collider[] _colliders;
	InputAction _interact;
	Vector3 _position;
	Quaternion _closedRotation;
	Vector3 _hingeAxis;   // in the door's own space, pointing up
	bool _isOpen;
	float _swing;         // 0 = closed, 1 = fully open

	void Awake()
	{
		// Assign the controller in Awake, not Start: the mover registers with KinematicCharacterSystem
		// when enabled, and the system can tick before Start runs. It also has to be assigned even if
		// the door turns itself off below, because the system asks every mover for its pose.
		GetComponent<PhysicsMover>().MoverController = this;

		// The mover works in world space.
		_position = transform.position;
		_closedRotation = transform.rotation;
		_hingeAxis = FindUpAxis(_closedRotation);

		_interact = InputSystem.actions["Interact"];
		_colliders = GetComponentsInChildren<Collider>();
		if (_colliders.Length == 0)
		{
			Debug.LogError("Door: no collider on the door or its children, so the player can't aim at it.", this);
			enabled = false; // the door stays shut
		}
	}

	void Update()
	{
		if (!GameState.InputBlocked && !Player._isRespawning && _interact.WasPressedThisFrame() && IsPlayerAimingAtDoor())
			_isOpen = !_isOpen;
	}

	// Called by the PhysicsMover every physics tick.
	public void UpdateMovement(out Vector3 goalPosition, out Quaternion goalRotation, float deltaTime)
	{
		_swing = Mathf.MoveTowards(_swing, _isOpen ? 1f : 0f, deltaTime / swingDuration);
		float angle = openAngle * Mathf.SmoothStep(0f, 1f, _swing);

		// Turning around the door's own axis keeps the hinge line exactly in place, even when the door
		// is tilted a little or sits under a tilted or scaled parent.
		goalPosition = _position;
		goalRotation = _closedRotation * Quaternion.AngleAxis(angle, _hingeAxis);
	}

	// True if the player's camera is close to the door and aiming at it.
	bool IsPlayerAimingAtDoor()
	{
		// The camera belongs to the player, which is spawned after the scene loads.
		Camera camera = Camera.main;
		if (camera == null)
			return false;

		Ray aim = new Ray(camera.transform.position, camera.transform.forward);
		foreach (Collider doorCollider in _colliders)
		{
			if (doorCollider.Raycast(aim, out _, useDistance))
				return true;
		}
		return false;
	}

	// The door's own X, Y or Z axis that points most nearly straight up, flipped to point up.
	static Vector3 FindUpAxis(Quaternion rotation)
	{
		Vector3 best = Vector3.up;
		float bestDot = 0f;
		foreach (Vector3 axis in new[] { Vector3.right, Vector3.up, Vector3.forward })
		{
			float dot = Vector3.Dot(rotation * axis, Vector3.up);
			if (Mathf.Abs(dot) > Mathf.Abs(bestDot))
			{
				best = axis;
				bestDot = dot;
			}
		}
		return bestDot < 0f ? -best : best;
	}

	// Draws the hinge line the door turns around, to check that the pivot is in the right place.
	void OnDrawGizmosSelected()
	{
		Vector3 hinge = transform.rotation * FindUpAxis(transform.rotation);
		float length = TryGetComponent(out Renderer doorRenderer) ? doorRenderer.bounds.size.y : 2f;

		Gizmos.color = Color.yellow;
		Gizmos.DrawLine(transform.position - hinge * length, transform.position + hinge * length);
	}
}
