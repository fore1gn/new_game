using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using KinematicCharacterController;

// A zip line. The player grabs the handle by looking at it from close by and pressing Interact. The
// player is pulled up to hang under the handle, and the handle carries them to the far end. It speeds
// up gently when it sets off and slows down before it stops. There it lets go of them, and after a
// short wait the empty handle slides back to the start, ready to use again.
//
// Put this on the handle and drag an empty object that marks the far end into End. Place End where
// the middle of the handle should stop. Select the handle to see the path and where the handle ends
// up. The handle needs a renderer, which is used to work out where it is and to aim at it, so it
// doesn't need a collider.
//
// Without a Line, the handle goes in a straight line to End. With one (the long cable the handle runs
// along), it follows the line's shape instead: it keeps the offset it has from the line where it is
// placed, and stops at the point on the line closest to End. The line must be made of cross-sections
// joined by straight pieces, like a strip or a tube. The bends between the pieces are rounded off a
// little so the ride doesn't jolt there. The line's shape is read in the editor whenever this
// component changes, because the mesh can't be read while the game runs. After changing the line's
// model, right-click this component and choose Read Line Shape.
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

	// How far before and after each bend in the line the path starts curving, in metres. This keeps
	// the handle within a few centimetres of the line.
	const float BendRounding = 3f;
	const int BendSteps = 8;

	[Tooltip("An empty object placed where the middle of the handle should stop.")]
	[SerializeField] Transform end;
	[Tooltip("Optional. The long cable the handle runs along. The handle follows its shape instead of going straight to End.")]
	[SerializeField] MeshFilter line;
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

	// The middle of each cross-section of the line, in order from one end to the other, in the line
	// mesh's own space. Read from the mesh in the editor (see ReadLineShape).
	[SerializeField, HideInInspector] Vector3[] lineShape;

	MoverDriver _handleDriver;
	MoverDriver _cableDriver; // null if there is no cable
	Renderer _handleRenderer;
	InputAction _interact;

	Vector3 _startPosition;  // where the handle is placed in the scene
	Vector3[] _path;         // the handle's positions on the way, from the start to where it stops
	float[] _pathDistances;  // metres from the start to each point of _path
	float _distance;         // length of the whole trip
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
		if (line != null && !HasLineShape())
			Debug.LogError("ZipLine: the line's shape hasn't been read, so the handle goes straight to End. In the editor, right-click the ZipLine component and choose Read Line Shape.", this);

		// The handle only slides, it never turns, so this offset holds for the whole trip.
		Bounds bounds = _handleRenderer.bounds;
		_gripOffset = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z) - _startPosition;

		List<Vector3> path = BuildPath(_startPosition, bounds);
		_path = path.ToArray();
		_pathDistances = Distances(path);
		_distance = _pathDistances[_pathDistances.Length - 1];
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
		if (_state != State.Idle || GameState.InputBlocked || Player._isRespawning)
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
				bool arrived = Travel(true, dt);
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
				if (Travel(false, dt))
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

	// Moves the handle along the path, out to the far end or back to the start, speeding up gently
	// from a standstill, cruising at travelSpeed, and slowing down in time to stop exactly at the end.
	// stoppingSpeed is the fastest the handle can go and still stop within the distance left. Short
	// trips never reach travelSpeed. Returns true on arrival.
	bool Travel(bool outward, float dt)
	{
		float stoppingSpeed = Mathf.Sqrt(2f * (travelSpeed / slowDownTime) * (_distance - _travelled));
		_speed = Mathf.Min(Mathf.Min(_speed + travelSpeed / speedUpTime * dt, travelSpeed), stoppingSpeed);
		_travelled = Mathf.Min(_travelled + _speed * dt, _distance);
		_handleDriver.Position = PointAlong(_path, _pathDistances, outward ? _travelled : _distance - _travelled);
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

	bool HasLineShape()
	{
		return lineShape != null && lineShape.Length >= 2;
	}

	// The positions the handle goes through, from where it is placed to where it stops.
	List<Vector3> BuildPath(Vector3 handlePosition, Bounds handleBounds)
	{
		Vector3 middleOffset = handleBounds.center - handlePosition; // from the handle's position to its middle
		if (line == null || !HasLineShape())
			return new List<Vector3> { handlePosition, end.position - middleOffset };

		List<Vector3> curve = RoundedLine();
		float[] along = Distances(curve);

		// The handle keeps the offset it has from the line where it is placed, and stops where its
		// middle comes closest to End. The trip can run either way along the line.
		float from = ClosestDistanceAlong(curve, along, handleBounds.center);
		Vector3 offset = handlePosition - PointAlong(curve, along, from);
		float to = ClosestDistanceAlong(curve, along, end.position - middleOffset - offset);

		List<Vector3> path = new List<Vector3> { handlePosition };
		if (to > from)
		{
			for (int i = 0; i < curve.Count; i++)
				if (along[i] > from && along[i] < to)
					path.Add(curve[i] + offset);
		}
		else
		{
			for (int i = curve.Count - 1; i >= 0; i--)
				if (along[i] < from && along[i] > to)
					path.Add(curve[i] + offset);
		}
		path.Add(PointAlong(curve, along, to) + offset);
		return path;
	}

	// The middle of the line in world space, with each bend rounded off a little.
	List<Vector3> RoundedLine()
	{
		Vector3[] corners = new Vector3[lineShape.Length];
		for (int i = 0; i < corners.Length; i++)
			corners[i] = line.transform.TransformPoint(lineShape[i]);

		List<Vector3> points = new List<Vector3> { corners[0] };
		for (int i = 1; i < corners.Length - 1; i++)
		{
			Vector3 corner = corners[i];
			Vector3 toPrevious = corners[i - 1] - corner;
			Vector3 toNext = corners[i + 1] - corner;
			// Never round off more than half of a straight piece, so neighbouring bends don't overlap.
			float cut = Mathf.Min(BendRounding, toPrevious.magnitude * 0.5f, toNext.magnitude * 0.5f);
			Vector3 enter = corner + toPrevious.normalized * cut;
			Vector3 leave = corner + toNext.normalized * cut;
			for (int step = 0; step <= BendSteps; step++)
			{
				float t = step / (float)BendSteps;
				points.Add(Vector3.Lerp(Vector3.Lerp(enter, corner, t), Vector3.Lerp(corner, leave, t), t));
			}
		}
		points.Add(corners[corners.Length - 1]);
		return points;
	}

	// Metres from the first point to each point, going through them in order.
	static float[] Distances(List<Vector3> points)
	{
		float[] distances = new float[points.Count];
		for (int i = 1; i < points.Count; i++)
			distances[i] = distances[i - 1] + Vector3.Distance(points[i - 1], points[i]);
		return distances;
	}

	// The point `distance` metres along `points`.
	static Vector3 PointAlong(IReadOnlyList<Vector3> points, float[] distances, float distance)
	{
		for (int i = 1; i < points.Count; i++)
		{
			if (distance <= distances[i])
			{
				float length = distances[i] - distances[i - 1];
				return length > 0f ? Vector3.Lerp(points[i - 1], points[i], (distance - distances[i - 1]) / length) : points[i];
			}
		}
		return points[points.Count - 1];
	}

	// How many metres along `points` the point on them closest to `target` is.
	static float ClosestDistanceAlong(List<Vector3> points, float[] distances, Vector3 target)
	{
		float closest = float.MaxValue;
		float result = 0f;
		for (int i = 1; i < points.Count; i++)
		{
			Vector3 piece = points[i] - points[i - 1];
			float t = piece.sqrMagnitude > 0f ? Mathf.Clamp01(Vector3.Dot(target - points[i - 1], piece) / piece.sqrMagnitude) : 0f;
			float gap = (points[i - 1] + piece * t - target).sqrMagnitude;
			if (gap < closest)
			{
				closest = gap;
				result = distances[i - 1] + (distances[i] - distances[i - 1]) * t;
			}
		}
		return result;
	}

#if UNITY_EDITOR
	// Reads the line's shape whenever this component changes in the editor.
	void OnValidate()
	{
		if (!Application.isPlaying)
			ReadLineShape(false);
	}

	[ContextMenu("Read Line Shape")]
	void ReadLineShapeNow()
	{
		ReadLineShape(true);
	}

	// Stores the middle of each of the line's cross-sections. The editor can read the mesh even when
	// Read/Write is off in the model's import settings, but the game can't, so it is read here.
	void ReadLineShape(bool report)
	{
		Vector3[] shape = null;
		if (line != null && line.sharedMesh != null)
		{
			shape = FindCrossSections(line.sharedMesh.vertices);
			if (shape == null)
				Debug.LogError("ZipLine: couldn't read the line's shape, so the handle will go straight to End. Try turning on Read/Write in the line model's import settings.", this);
			else if (report)
				Debug.Log($"ZipLine: read {shape.Length} cross-sections from the line.", this);
		}

		if (SameShape(shape, lineShape))
			return;
		lineShape = shape;
		UnityEditor.EditorUtility.SetDirty(this);
		if (gameObject.scene.IsValid())
			UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
	}

	// The middle of each cross-section of a line mesh, in order from one end to the other. The line
	// runs between the two vertices furthest apart. The vertices of one cross-section sit close
	// together along it, and the gaps between cross-sections are much bigger.
	static Vector3[] FindCrossSections(Vector3[] vertices)
	{
		if (vertices.Length < 2)
			return null;

		Vector3 first = Furthest(vertices, vertices[0]);
		Vector3 direction = (Furthest(vertices, first) - first).normalized;

		Vector3[] sorted = (Vector3[])vertices.Clone();
		float[] along = new float[sorted.Length];
		for (int i = 0; i < sorted.Length; i++)
			along[i] = Vector3.Dot(sorted[i] - first, direction);
		System.Array.Sort(along, sorted);

		float biggestGap = 0f;
		for (int i = 1; i < along.Length; i++)
			biggestGap = Mathf.Max(biggestGap, along[i] - along[i - 1]);

		List<Vector3> middles = new List<Vector3>();
		int sectionStart = 0;
		for (int i = 1; i <= sorted.Length; i++)
		{
			if (i < sorted.Length && along[i] - along[i - 1] <= biggestGap * 0.1f)
				continue; // still in the same cross-section

			Vector3 sum = Vector3.zero;
			for (int j = sectionStart; j < i; j++)
				sum += sorted[j];
			middles.Add(sum / (i - sectionStart));
			sectionStart = i;
		}
		return middles.Count >= 2 ? middles.ToArray() : null;
	}

	static Vector3 Furthest(Vector3[] points, Vector3 from)
	{
		Vector3 furthest = from;
		float furthestDistance = -1f;
		foreach (Vector3 point in points)
		{
			float distance = (point - from).sqrMagnitude;
			if (distance > furthestDistance)
			{
				furthest = point;
				furthestDistance = distance;
			}
		}
		return furthest;
	}

	static bool SameShape(Vector3[] a, Vector3[] b)
	{
		int lengthA = a == null ? 0 : a.Length;
		int lengthB = b == null ? 0 : b.Length;
		if (lengthA != lengthB)
			return false;
		for (int i = 0; i < lengthA; i++)
			if (a[i] != b[i])
				return false;
		return true;
	}
#endif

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

	// Shows the path and where the handle and cable stop, to help place End.
	void OnDrawGizmosSelected()
	{
		if (Application.isPlaying || end == null || !TryGetComponent(out Renderer handleRenderer))
			return; // the path is measured from where things are placed, so only draw it in edit mode

		Bounds bounds = handleRenderer.bounds;
		Vector3 middleOffset = bounds.center - transform.position;
		List<Vector3> path = BuildPath(transform.position, bounds);
		Vector3 stop = path[path.Count - 1] + middleOffset; // where the middle of the handle stops

		Gizmos.color = Color.cyan;
		for (int i = 1; i < path.Count; i++)
			Gizmos.DrawLine(path[i - 1] + middleOffset, path[i] + middleOffset);
		Gizmos.DrawWireCube(stop, bounds.size);
		if (cable != null && cable.TryGetComponent(out Renderer cableRenderer))
			Gizmos.DrawWireCube(cableRenderer.bounds.center + (stop - bounds.center), cableRenderer.bounds.size);
	}
}
