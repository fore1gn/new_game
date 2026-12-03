using UnityEngine;
using UnityEngine.InputSystem;

// Lets the player use things (anything with an IInteractable) by looking at them from close by and
// pressing Interact. While the player aims at something usable, the scene's InteractionPrompt shows
// what pressing the key would do.
//
// Put this on the player. It aims from the main camera, like the doors and levers do. Solid objects
// block the view of usable things behind them; triggers don't, unless they're usable themselves.
public class PlayerInteractor : MonoBehaviour
{
	[Tooltip("How far from the camera the player can use things, in metres.")]
	[SerializeField, Min(0f)] float reach = 3f;
	[Tooltip("Layers to check. Usable things and anything that should block the view of them must be on one of these.")]
	[SerializeField] LayerMask layers = Physics.DefaultRaycastLayers;

	readonly RaycastHit[] _hits = new RaycastHit[16];
	InputAction _interact;
	InteractionPrompt _prompt;

	void Awake()
	{
		_interact = InputSystem.actions["Interact"];
	}

	void Start()
	{
		// The player is spawned after the scene loads, so the prompt can't be assigned in the prefab.
		// It may be inactive (hidden) right now, so look for inactive objects too.
		_prompt = FindFirstObjectByType<InteractionPrompt>(FindObjectsInactive.Include);
		if (_prompt == null)
			Debug.LogWarning("PlayerInteractor: no InteractionPrompt in the scene, so nothing shows what the player can use.", this);
	}

	void OnDisable()
	{
		if (_prompt != null)
			_prompt.Hide();
	}

	void Update()
	{
		IInteractable target = GameState.InputBlocked || Player._isRespawning ? null : FindTarget();

		if (_prompt != null)
		{
			if (target != null)
				_prompt.Show(target.InteractionPrompt);
			else
				_prompt.Hide();
		}

		if (target != null && _interact.WasPressedThisFrame())
			target.Interact();
	}

	// The usable thing the player is aiming at within reach, or null.
	IInteractable FindTarget()
	{
		Camera camera = Camera.main;
		if (camera == null)
			return null;

		Transform aim = camera.transform;
		int count = Physics.RaycastNonAlloc(aim.position, aim.forward, _hits, reach, layers, QueryTriggerInteraction.Collide);

		// The nearest hit that counts decides: a usable thing, or a solid object in the way.
		IInteractable target = null;
		float nearest = float.PositiveInfinity;
		for (int i = 0; i < count; i++)
		{
			RaycastHit hit = _hits[i];
			if (hit.distance >= nearest)
				continue;

			Collider hitCollider = hit.collider;
			if (hitCollider.transform.IsChildOf(transform))
				continue; // the player's own colliders

			IInteractable interactable = hitCollider.GetComponentInParent<IInteractable>();
			if (interactable is Behaviour behaviour && !behaviour.isActiveAndEnabled)
				interactable = null;
			if (interactable == null && hitCollider.isTrigger)
				continue; // triggers only matter if they're usable

			nearest = hit.distance;
			target = interactable;
		}
		return target;
	}
}
