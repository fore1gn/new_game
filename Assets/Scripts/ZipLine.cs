using UnityEngine;
using UnityEngine.InputSystem;
using KinematicCharacterController;

// A zip line. The player grabs the handle by looking at it from close by and pressing Interact. The
// player is pulled up to hang under the handle, and the handle carries them in a straight line to
// the far end. It speeds up gently when it sets off and slows down before it stops. There it lets
// go of them, and after a short wait the empty handle slides back to the start, ready to use again.
//
// Put this on the handle and drag an empty object that marks the far end into End. Place End where
// the middle of the handle should stop. Select the handle to see the path and where the handle ends
// up. The handle needs a renderer, which is used to work out where it is and to aim at it, so it
// doesn't need a collider.
//
// The cable is a separate object that moves with the handle and keeps the offset it has from it in
// the scene. It must NOT be a child of the handle. Adding this component adds a PhysicsMover (and a
// kinematic Rigidbody) to the handle, and the cable needs one too. The PhysicsMovers make the
// character controller move them in step with the player, so they don't jitter on screen.
//
// Optionally, a lift (such as the one that brings the player up to the zip line) is sent back to
// where it is placed in the scene when a ride reaches the far end, so it's waiting there next time.
[DefaultExecutionOrder(-200)] // Before KinematicCharacterSystem (-100), which moves the movers and the player.
[RequireComponent(typeof(PhysicsMover))]
public class ZipLine : MonoBehaviour
{
	enum State { Idle, Grabbing, Riding, AtEnd, Returning }

	[Tooltip("An empty object placed where the middle of the handle should stop.")]
	[SerializeField] Transform end;
	[Tooltip("Optional. The cable the handle hangs from. It moves with the handle. Give it a PhysicsMover, and don't make it a child of the handle.")]
	[SerializeField] PhysicsMover cable;
	[Tooltip("Optional. A lift that goes back to where it is placed in the scene when a ride reaches the far end. It travels the way it normally does.")]
	[SerializeField] Elevator elevator;

	[Header("Grab")]
	[Tooltip("How close the player's camera has to be to the handle, in metres.")]
	[SerializeField, Min(0f)] float useDistance = 3f;
	[Tooltip("Seconds it takes to pull the player up under the handle before it sets off.")]
	[SerializeField, Min(0.01f)] float grabDuration = 0.4f;
	[Tooltip("Space between the top of the player and the bottom of the handle while they hang from it, in metres.")]
	[SerializeField] float headroom = 0.2f;

	[Header("Travel")]
	[Tooltip("Top speed in metres per second.")]
	[SerializeField, Min(0.01f)] float travelSpeed = 12f;
	[Tooltip("Seconds the handle takes to reach Travel Speed after it sets off.")]
	[SerializeField, Min(0.01f)] float speedUpTime = 1.5f;
	[Tooltip("Seconds the handle takes to slow down to a stop at the far end.")]
	[SerializeField, Min(0.01f)] float slowDownTime = 1f;
	[Tooltip("Seconds the empty handle waits at the far end before sliding back to the start.")]
	[SerializeField, Min(0f)] float returnDelay = 1.5f;

	MoverDriver _handleDriver;
	MoverDriver _cableDriver; // null if there is no cable
	Renderer _handleRenderer;
	InputAction _interact;

	Vector3 _startPosition;  // where the handle is placed in the scene
	Vector3 _endPosition;    // where the handle stops at the far end
	float _distance;
	Vector3 _gripOffset;     // the bottom middle of the handle, relative to the handle's position
	Vector3 _cableOffset;    // the cable's position relative to the handle's

	State _state = State.Idle;
	float _timer;            // Grabbing: seconds since the grab. AtEnd: seconds left before going back.
	float _travelled;        // metres covered on the current trip
	float _speed;            // current speed in metres per second

	Player _rider;           // null when nobody is hanging from the handle
	Vector3 _grabFrom;       // where the player was standing when they grabbed the handle
	float _hangDepth;        // how far below the bottom of the handle the player's feet hang

	// Where the rider's feet should be this tick. Player moves there while it hangs from the handle.
	public Vector3 RiderPosition { get; private set; }

	void Awake()
	{
		// Assign the controllers in Awake, not Start: the movers register with KinematicCharacterSystem
		// when enabled, and the system can tick before Start runs. They also have to be assigned before
		// bailing out below, because the system asks every mover for its pose, and a mover with no
		// controller throws there, which stops the system before it moves the player.
		_handleDriver = Attach(GetComponent<PhysicsMover>());
		_startPosition = _handleDriver.Position;
		if (cable != null)
		{
			_cableDriver = Attach(cable);
			_cableOffset = _cableDriver.Position - _startPosition;
			if (cable.transform.IsChildOf(transform))
				Debug.LogError("ZipLine: the cable must not be a child of the handle. It is moved by its own PhysicsMover.", this);
		}

		_interact = InputSystem.actions["Interact"];

		if (end == null)
		{
			Debug.LogError("ZipLine: no end assigned, so the zip line won't work. Place an empty object where the handle should stop and drag it into End.", this);
			enabled = false; // the handle and cable stay where they are
			return;
		}
		if (!TryGetComponent(out _handleRenderer))
		{
			Debug.LogError("ZipLine: the handle needs a renderer, which is used to work out where it is and to aim at it.", this);
			enabled = false;
			return;
		}

		// The handle only slides, it never turns, so these offsets hold for the whole trip.
		Bounds bounds = _handleRenderer.bounds;
		_gripOffset = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z) - _startPosition;
		_endPosition = _startPosition + (end.position - bounds.center);
		_distance = Vector3.Distance(_startPosition, _endPosition);
	}

	static MoverDriver Attach(PhysicsMover mover)
	{
		MoverDriver driver = new MoverDriver { Position = mover.transform.position, Rotation = mover.transform.rotation };
		mover.MoverController = driver;
		return driver;
	}

	void OnDisable()
	{
		LetGo(); // so the player isn't left stuck in the air
	}

	void Update()
	{
		if (_state != State.Idle || PauseMenu.isMenuOpen || Player._isRespawning)
			return;
		if (!_interact.WasPressedThisFrame() || !IsPlayerAimingAtHandle())
			return;

		foreach (KinematicCharacterMotor motor in KinematicCharacterSystem.CharacterMotors)
		{
			if (motor.CharacterController is Player player)
			{
				Grab(player, motor);
				return;
			}
		}
	}

	void Grab(Player player, KinematicCharacterMotor motor)
	{
		_rider = player;
		_grabFrom = motor.TransientPosition;
		// Hang the player so the top of their capsule is just under the handle.
		_hangDepth = motor.Capsule.center.y + motor.Capsule.height * 0.5f + headroom;
		RiderPosition = _grabFrom;
		_timer = 0f;
		_state = State.Grabbing;
		player.GrabZipLine(this);
	}

	void LetGo()
	{
		if (_rider == null)
			return;
		_rider.LetGoOfZipLine();
		_rider = null;
	}

	void FixedUpdate()
	{
		float dt = Time.deltaTime;

		// If the player dies on the way, let go of them. A ride that has set off carries on to the end.
		if (_rider != null && Player._isRespawning)
		{
			LetGo();
			if (_state == State.Grabbing)
				_state = State.Idle;
		}

		switch (_state)
		{
			case State.Grabbing:
				_timer += dt;
				RiderPosition = Vector3.Lerp(_grabFrom, HangPosition(), Mathf.SmoothStep(0f, 1f, _timer / grabDuration));
				if (_timer >= grabDuration)
					SetOff(State.Riding);
				break;

			case State.Riding:
				bool arrived = Travel(_startPosition, _endPosition, dt);
				RiderPosition = HangPosition();
				if (arrived)
				{
					LetGo();
					_state = State.AtEnd;
					_timer = returnDelay;
					if (elevator != null)
						elevator.ReturnToStart();
				}
				break;

			case State.AtEnd:
				_timer -= dt;
				if (_timer <= 0f)
					SetOff(State.Returning);
				break;

			case State.Returning:
				if (Travel(_endPosition, _startPosition, dt))
					_state = State.Idle;
				break;
		}

		if (_cableDriver != null)
			_cableDriver.Position = _handleDriver.Position + _cableOffset;
	}

	void SetOff(State state)
	{
		_state = state;
		_travelled = 0f;
		_speed = 0f;
	}

	// Moves the handle along the line from `from` to `to`, speeding up gently from a standstill,
	// cruising at travelSpeed, and slowing down in time to stop exactly at `to`. stoppingSpeed is the
	// fastest the handle can go and still stop within the distance left. Short lines never reach
	// travelSpeed. Returns true on arrival.
	bool Travel(Vector3 from, Vector3 to, float dt)
	{
		float stoppingSpeed = Mathf.Sqrt(2f * (travelSpeed / slowDownTime) * (_distance - _travelled));
		_speed = Mathf.Min(Mathf.Min(_speed + travelSpeed / speedUpTime * dt, travelSpeed), stoppingSpeed);
		_travelled = Mathf.Min(_travelled + _speed * dt, _distance);
		_handleDriver.Position = Vector3.MoveTowards(from, to, _travelled);
		return _travelled >= _distance;
	}

	// Where the rider's feet go to hang under the handle where it is now.
	Vector3 HangPosition()
	{
		return _handleDriver.Position + _gripOffset + Vector3.down * _hangDepth;
	}

	// True if the player's camera is close to the handle and aiming at it.
	bool IsPlayerAimingAtHandle()
	{
		// The camera belongs to the player, which is spawned after the scene loads.
		Camera camera = Camera.main;
		if (camera == null)
			return false;

		Ray aim = new Ray(camera.transform.position, camera.transform.forward);
		return _handleRenderer.bounds.IntersectRay(aim, out float distance) && distance <= useDistance;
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

	// Shows the path and where the handle and cable end up at the far end, to help place End.
	void OnDrawGizmosSelected()
	{
		if (Application.isPlaying || end == null || !TryGetComponent(out Renderer handleRenderer))
			return; // the outlines are measured from where things are placed, so only draw them in edit mode

		Bounds bounds = handleRenderer.bounds;
		Vector3 offset = end.position - bounds.center;

		Gizmos.color = Color.cyan;
		Gizmos.DrawLine(bounds.center, end.position);
		Gizmos.DrawWireCube(end.position, bounds.size);
		if (cable != null && cable.TryGetComponent(out Renderer cableRenderer))
			Gizmos.DrawWireCube(cableRenderer.bounds.center + offset, cableRenderer.bounds.size);
	}
}
