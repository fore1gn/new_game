using UnityEngine;
using KinematicCharacterController;

// A Dark Souls style lift. Stepping on the button presses it down, and after a short wait the
// platform and the button travel together to the other end: up if the lift was at the bottom,
// down if it was at the top. To use it again the player has to step off the button and back on.
// The lift speeds up gently when it sets off and slows down before it stops. An optional
// counterweight moves the opposite way, in step with the platform. ElevatorLever calls the lift
// from the other end through CallTo.
//
// Put this on the platform. The platform, button and counterweight are separate objects (the
// button and counterweight must NOT be children of the platform). Each needs a PhysicsMover,
// which adds a kinematic Rigidbody; the PhysicsMover is what makes the character controller
// carry the player along. Only the platform has a collider. The button is just a visual that
// sinks when the player stands on the platform with their feet over it. (Two moving colliders
// side by side make the character controller fling the player when the lift goes down.)
[DefaultExecutionOrder(-200)] // Before KinematicCharacterSystem (-100), which moves the movers.
[RequireComponent(typeof(PhysicsMover))]
public class Elevator : MonoBehaviour
{
	public enum CallResult { Coming, AlreadyHere, Busy }

	enum State { Idle, Starting, Moving }

	[SerializeField] PhysicsMover button;

	[Header("Travel")]
	[Tooltip("Height of the other end, measured from where the platform is placed in the scene. Positive if the other end is above, negative if it is below.")]
	[SerializeField] float travelDistance = 10f;
	[Tooltip("Top speed in metres per second.")]
	[SerializeField, Min(0.01f)] float travelSpeed = 3f;
	[Tooltip("Seconds the lift takes to reach Travel Speed after it sets off.")]
	[SerializeField, Min(0.01f)] float speedUpTime = 1.5f;
	[Tooltip("Seconds the lift takes to slow down to a stop at the other end.")]
	[SerializeField, Min(0.01f)] float slowDownTime = 0.75f;

	[Header("Button")]
	[Tooltip("How far the button sinks when pressed. Set it to how far the button sticks up above the platform's collider to make it flush.")]
	[SerializeField, Min(0f)] float pressDepth = 0.08f;
	[Tooltip("Seconds the button takes to sink, and to come back up.")]
	[SerializeField, Min(0.01f)] float pressDuration = 0.25f;
	[Tooltip("Seconds to wait after the button is fully down before the lift starts moving.")]
	[SerializeField, Min(0f)] float startDelay = 0.5f;

	[Header("Counterweight")]
	[Tooltip("Optional. Moves the opposite way to the platform, starting and stopping with it.")]
	[SerializeField] PhysicsMover counterweight;
	[Tooltip("How far the counterweight travels. It covers this distance in the time the platform covers Travel Distance, so the two don't have to match.")]
	[SerializeField, Min(0f)] float counterweightDistance = 10f;

	MoverDriver _platformDriver;
	MoverDriver _buttonDriver;
	MoverDriver _counterweightDriver; // null if there is no counterweight
	Rigidbody _platformBody;

	Vector3 _startPosition;       // where the platform is placed in the scene
	Vector3 _endPosition;         // the other end
	Vector3 _buttonOffset;        // button position relative to the platform, when not pressed
	Vector2 _buttonCenter;        // the button's middle seen from above (x, z)
	float _buttonRadius;
	Vector3 _counterweightStart;  // where the counterweight is placed in the scene
	float _counterweightRatio;    // metres the counterweight moves per metre the platform moves

	State _state = State.Idle;
	bool _atStart = true;
	float _startTimer;            // time left before the lift starts moving
	float _travelled;             // metres covered on the current trip
	float _speed;                 // current speed in metres per second
	float _press;                 // 0 = button up, 1 = fully pressed
	bool _buttonHeld;             // the button started this trip, so it stays down until the end
	bool _wasOccupied;

	public bool IsBusy => _state != State.Idle;

	void Awake()
	{
		// Assign the controllers in Awake, not Start: the movers register with
		// KinematicCharacterSystem when enabled, and the system can tick before Start runs.
		_platformDriver = Attach(GetComponent<PhysicsMover>());
		_platformBody = GetComponent<Rigidbody>();
		_startPosition = _platformDriver.Position;
		_endPosition = _startPosition + Vector3.up * travelDistance;

		// Attach the counterweight before bailing out over a missing button. KinematicCharacterSystem
		// asks every mover for its pose each tick, and a mover with no controller throws there, which
		// stops the system before it moves the player.
		if (counterweight != null)
		{
			_counterweightDriver = Attach(counterweight);
			_counterweightStart = _counterweightDriver.Position;
			_counterweightRatio = counterweightDistance / Mathf.Max(Mathf.Abs(travelDistance), 0.0001f);
		}

		if (button == null)
		{
			Debug.LogError("Elevator: no button assigned, so the lift won't work. Add a PhysicsMover to the button and drag it into Button.", this);
			enabled = false; // the platform and counterweight stay where they are
			return;
		}
		if (button.transform.IsChildOf(transform) || (counterweight != null && counterweight.transform.IsChildOf(transform)))
			Debug.LogError("Elevator: the button and counterweight must not be children of the platform. Each one is moved by its own PhysicsMover.", this);

		_buttonDriver = Attach(button);
		_buttonOffset = _buttonDriver.Position - _startPosition;

		// The lift only moves vertically, so the button's outline seen from above never moves.
		if (button.TryGetComponent(out Renderer buttonRenderer))
		{
			Bounds bounds = buttonRenderer.bounds;
			_buttonCenter = new Vector2(bounds.center.x, bounds.center.z);
			_buttonRadius = Mathf.Min(bounds.extents.x, bounds.extents.z);
		}
		else
			Debug.LogError("Elevator: the button needs a renderer, which is used to work out where it is.", this);

		if (button.TryGetComponent(out Collider _))
			Debug.LogWarning("Elevator: remove the button's collider. The player should only stand on the platform's collider, or the lift can fling them when it goes down.", this);
	}

	static MoverDriver Attach(PhysicsMover mover)
	{
		MoverDriver driver = new MoverDriver { Position = mover.transform.position, Rotation = mover.transform.rotation };
		mover.MoverController = driver;
		return driver;
	}

	void FixedUpdate()
	{
		float dt = Time.deltaTime;
		bool occupied = IsSomeoneOnButton();
		bool steppedOn = occupied && !_wasOccupied;
		_wasOccupied = occupied;

		switch (_state)
		{
			case State.Idle:
				if (steppedOn)
				{
					_state = State.Starting;
					_startTimer = pressDuration + startDelay;
					_buttonHeld = true;
				}
				break;

			case State.Starting:
				_startTimer -= dt;
				if (_startTimer <= 0f)
				{
					_state = State.Moving;
					_travelled = 0f;
					_speed = 0f;
				}
				break;

			case State.Moving:
				// Speed up gently from a standstill, cruise at travelSpeed, and slow down in time to
				// stop exactly at the end. stoppingSpeed is the fastest the lift can go and still
				// stop within the distance left. Short trips never reach travelSpeed.
				float distance = Mathf.Abs(travelDistance);
				float stoppingSpeed = Mathf.Sqrt(2f * (travelSpeed / slowDownTime) * (distance - _travelled));
				_speed = Mathf.Min(Mathf.Min(_speed + travelSpeed / speedUpTime * dt, travelSpeed), stoppingSpeed);
				_travelled = Mathf.Min(_travelled + _speed * dt, distance);

				Vector3 from = _atStart ? _startPosition : _endPosition;
				Vector3 to = _atStart ? _endPosition : _startPosition;
				_platformDriver.Position = Vector3.MoveTowards(from, to, _travelled);
				if (_travelled >= distance)
				{
					_atStart = !_atStart;
					_state = State.Idle;
					_buttonHeld = false;
				}
				break;
		}

		// The button stays down while someone is standing on it, and for the whole trip when it
		// started the trip. It stays up when the lift is called from the other end.
		bool pressed = occupied || _buttonHeld;
		_press = Mathf.MoveTowards(_press, pressed ? 1f : 0f, dt / pressDuration);

		Vector3 platformPosition = _platformDriver.Position;
		_buttonDriver.Position = platformPosition + _buttonOffset + Vector3.down * (pressDepth * _press);
		if (_counterweightDriver != null)
			_counterweightDriver.Position = _counterweightStart - (platformPosition - _startPosition) * _counterweightRatio;
	}

	// Brings the lift to the end nearest to `point` (by height), e.g. from a call lever there.
	// Does nothing if the lift is already at that end or already on the move.
	public CallResult CallTo(Vector3 point)
	{
		if (_state != State.Idle)
			return CallResult.Busy;

		Vector3 here = _atStart ? _startPosition : _endPosition;
		Vector3 there = _atStart ? _endPosition : _startPosition;
		if (Mathf.Abs(point.y - here.y) <= Mathf.Abs(point.y - there.y))
			return CallResult.AlreadyHere;

		_state = State.Starting;
		_startTimer = startDelay;
		return CallResult.Coming;
	}

	// Sends the lift back to where it is placed in the scene, e.g. when the player has left the top on
	// the zip line. Does nothing if the lift is already there or already on the move.
	public CallResult ReturnToStart()
	{
		return CallTo(_startPosition);
	}

	// True if any KCC character (the player) is standing on the platform with their feet over the button.
	bool IsSomeoneOnButton()
	{
		foreach (KinematicCharacterMotor motor in KinematicCharacterSystem.CharacterMotors)
		{
			Collider ground = motor.GroundingStatus.GroundCollider;
			if (!motor.GroundingStatus.IsStableOnGround || ground == null || ground.attachedRigidbody != _platformBody)
				continue;

			Vector3 feet = motor.TransientPosition;
			if (Vector2.Distance(new Vector2(feet.x, feet.z), _buttonCenter) <= _buttonRadius)
				return true;
		}
		return false;
	}

	// Gives a PhysicsMover the pose worked out in FixedUpdate. The mover asks for it every physics tick.
	class MoverDriver : IMoverController
	{
		public Vector3 Position;
		public Quaternion Rotation;

		public void UpdateMovement(out Vector3 goalPosition, out Quaternion goalRotation, float deltaTime)
		{
			goalPosition = Position;
			goalRotation = Rotation;
		}
	}

	// Shows where the platform and counterweight end up at the other end, to help set
	// travelDistance and counterweightDistance.
	void OnDrawGizmosSelected()
	{
		if (Application.isPlaying)
			return; // the outlines are measured from where things are placed, so only draw them in edit mode

		Gizmos.color = Color.cyan;
		DrawOtherEnd(transform, Vector3.up * travelDistance);
		if (counterweight != null)
			DrawOtherEnd(counterweight.transform, Vector3.down * (Mathf.Sign(travelDistance) * counterweightDistance));
	}

	static void DrawOtherEnd(Transform target, Vector3 offset)
	{
		Gizmos.DrawLine(target.position, target.position + offset);
		if (target.TryGetComponent(out Renderer targetRenderer))
			Gizmos.DrawWireCube(targetRenderer.bounds.center + offset, targetRenderer.bounds.size);
	}
}
