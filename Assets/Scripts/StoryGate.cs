using Ink.Runtime;
using KinematicCharacterController;
using UnityEngine;

// A gate that the story opens: it slides straight up when an ink variable becomes true, and back
// down if the variable becomes false again. A choice in a conversation opens it by setting the
// variable, for example "~ gates_open = true" (see the guard in Assets/Dialogue/Guard.ink). The
// player can't open it by using it.
//
// Put this on the gate itself. It needs a collider (on it or a child) to block the way, and the
// variable must be declared with VAR in the ink story. Select the gate to see where it ends up
// when open.
//
// Adding this component also adds a PhysicsMover and a kinematic Rigidbody. The PhysicsMover makes
// the gate push the player out of the way when it comes down, instead of closing on them.
[RequireComponent(typeof(PhysicsMover))]
public class StoryGate : MonoBehaviour, IMoverController
{
	[Header("Story")]
	[Tooltip("The ink variable that opens the gate: true opens it, false closes it. Must be declared with VAR in the ink story.")]
	[SerializeField] string inkVariable = "gates_open";

	[Header("Movement")]
	[Tooltip("How far the gate rises when it opens, in metres. Select the gate to see where it ends up.")]
	[SerializeField] float liftHeight = 4f;
	[Tooltip("Seconds the gate takes to open, and to close.")]
	[SerializeField, Min(0.01f)] float moveDuration = 3f;

	Vector3 _closedPosition;
	Quaternion _rotation;
	Story _story;   // the story being watched, or null
	bool _isOpen;
	float _lift;    // 0 = closed, 1 = fully open

	public bool IsOpen => _isOpen;

	void Awake()
	{
		// Assign the controller in Awake, not Start: the mover registers with KinematicCharacterSystem
		// when enabled, and the system can tick before Start runs.
		GetComponent<PhysicsMover>().MoverController = this;

		// The mover works in world space.
		_closedPosition = transform.position;
		_rotation = transform.rotation;

		if (GetComponentInChildren<Collider>() == null)
			Debug.LogWarning("StoryGate: the gate has no collider, so it won't block the player.", this);
	}

	// The DialogueManager loads the story in its Awake, so it is ready by Start.
	void Start()
	{
		Story story = DialogueManager.Instance != null ? DialogueManager.Instance.Story : null;
		if (story == null)
		{
			Debug.LogError("StoryGate: there is no DialogueManager with a story in the scene, so the gate stays shut.", this);
			return;
		}

		try
		{
			story.ObserveVariable(inkVariable, OnVariableChanged);
		}
		catch (System.Exception e)
		{
			Debug.LogError($"StoryGate: can't watch the ink variable \"{inkVariable}\". Is it declared with VAR? ({e.Message})", this);
			return;
		}
		_story = story;

		// If the story starts with the gate open, it starts open.
		_isOpen = IsTrue(story.variablesState[inkVariable]);
		_lift = _isOpen ? 1f : 0f;
	}

	void OnDestroy()
	{
		// The story belongs to the DialogueManager, so stop it calling back into this destroyed gate.
		if (_story != null)
			_story.RemoveVariableObserver(OnVariableChanged, inkVariable);
	}

	// Called by the story when the variable changes, during the line that changes it.
	void OnVariableChanged(string variableName, object newValue)
	{
		_isOpen = IsTrue(newValue);
	}

	// Called by the PhysicsMover every physics tick.
	public void UpdateMovement(out Vector3 goalPosition, out Quaternion goalRotation, float deltaTime)
	{
		_lift = Mathf.MoveTowards(_lift, _isOpen ? 1f : 0f, deltaTime / moveDuration);
		goalPosition = _closedPosition + Vector3.up * (liftHeight * Mathf.SmoothStep(0f, 1f, _lift));
		goalRotation = _rotation;
	}

	// ink's true and false arrive as a bool. A number counts as true when it isn't 0.
	static bool IsTrue(object value)
	{
		return value is bool b ? b : value is int i && i != 0;
	}

	// Shows where the gate ends up when it is open, to help set Lift Height.
	void OnDrawGizmosSelected()
	{
		if (Application.isPlaying)
			return; // measured from where the gate is placed, so only drawn in edit mode

		Vector3 offset = Vector3.up * liftHeight;
		Gizmos.color = Color.cyan;
		Gizmos.DrawLine(transform.position, transform.position + offset);
		if (TryGetComponent(out Renderer gateRenderer))
			Gizmos.DrawWireCube(gateRenderer.bounds.center + offset, gateRenderer.bounds.size);
	}
}
