using UnityEngine;
using KinematicCharacterController;
using System;
using System.Collections;
using UnityEngine.InputSystem;

[RequireComponent(typeof(KinematicCharacterMotor))]
public class Player : MonoBehaviour, ICharacterController
{
	[Header("References")]
	[SerializeField] Camera mainCamera;
	[SerializeField] PlayerUI playerUI;

	[Header("Health")]
	[SerializeField] int maxHealth = 5;

	[Header("Respawn")]
	[SerializeField] private float respawnTime = 3f;

	[Header("Movement")]
	[SerializeField] float gravity = 40f;
	[SerializeField] float gravityMultiplier = 1.025f;
	public float groundAccel = 130f;
	public float airAccel = 50f;
	[SerializeField] float airSpeed = 1f;
	[SerializeField] float friction = 12f;
	[SerializeField] float jumpHeight = 12f;
	[SerializeField] float jumpBufferTime = 0.2f;
	[Tooltip("Layers the player can't stand on, however gentle the slope. The player slides off them like off a slope that's too steep, and can't walk or step up onto them. Keep these layers ticked in the motor's Stable Ground Layers, or the player can push back up them.")]
	[SerializeField] LayerMask noStandLayers;

	public event Action OnJump;
	public event Action OnLand;
	public float Speed => _motor.Velocity.magnitude;
	public int Health => _health;
	public int MaxHealth => maxHealth;

	KinematicCharacterMotor _motor;
	Quaternion _inputRot;
	Vector2 _moveInput;
	bool _jumpInput;
	bool _isJumpingThisFrame = false;
	float _jumpBufferCounter;

	private Vector3 _spawnPosition;
	private Quaternion _spawnRotation;
	private Renderer[] _renderers;
	private Collider[] _colliders;
	public static bool _isRespawning = false;
	int _health;

	// DEBUG noclip (toggled with N in editor/development builds).
	const float NoclipSpeed = 20f;
	const float NoclipBoostMultiplier = 3f;
	const float NoclipSharpness = 15f;
	bool _noclip;
	float _flyVertical;
	bool _flyBoost;

	// The zip line the player is hanging from, or null. While it is set, the zip line moves the
	// player, and gravity, movement input and ground snapping are off.
	ZipLine _zipLine;

	void Awake()
	{
		_motor = GetComponent<KinematicCharacterMotor>();
		// Assign in Awake (not Start): the motor registers with KinematicCharacterSystem on
		// instantiate, and the system's FixedUpdate can tick before this object's Start runs.
		_motor.CharacterController = this;
		if ((noStandLayers.value & ~_motor.StableGroundLayers.value) != 0)
			Debug.LogWarning("Player: tick the No Stand Layers in the motor's Stable Ground Layers too. Otherwise the motor doesn't notice the player is on them, and the player can push back up them.", this);
		_health = maxHealth;
		_renderers = GetComponentsInChildren<Renderer>(true);
		_colliders = GetComponentsInChildren<Collider>(true);
	}

	void Start()
	{
		_spawnPosition = transform.position;
		_spawnRotation = transform.rotation;
	}

	void Update()
	{
		if (_isRespawning)
		{
			_moveInput = Vector2.zero;
			_flyVertical = 0f;
			_jumpInput = false;
			if (playerUI != null)
				playerUI.SetSpeed(0f);
			return;
		}

		if (GameState.InputBlocked)
		{
			_moveInput = Vector2.zero;
			_flyVertical = 0f;
			// A conversation doesn't stop time, so a jump buffered just before it would go off during it.
			_jumpInput = false;
			_jumpBufferCounter = 0f;
			return;
		}

		UpdateInput();
		playerUI.SetSpeed(Speed);

#if UNITY_EDITOR || DEVELOPMENT_BUILD
		if (Keyboard.current != null)
		{
			// DEBUG: hardcoded teleports.
			if (Keyboard.current.tKey.wasPressedThisFrame)
			{
				_motor.SetPosition(new Vector3(-427.79f, 84.38f, 275.70f));
				_motor.BaseVelocity = Vector3.zero;
			}
			if (Keyboard.current.yKey.wasPressedThisFrame)
			{
				_motor.SetPosition(new Vector3(-189f, -70.5f, 221.88f));
				_motor.BaseVelocity = Vector3.zero;
			}

			// DEBUG: hardcoded noclip toggle.
			if (Keyboard.current.nKey.wasPressedThisFrame)
				SetNoclip(!_noclip);
		}
#endif
	}

	void UpdateInput()
	{
		_moveInput = InputSystem.actions["Move"].ReadValue<Vector2>();
		_jumpInput = InputSystem.actions["Jump"].WasPressedThisFrame() || Mouse.current.scroll.y.ReadValue() < -0.1f;
		_inputRot = mainCamera.transform.rotation;
		_flyVertical = (InputSystem.actions["Jump"].IsPressed() ? 1f : 0f) - (InputSystem.actions["Crouch"].IsPressed() ? 1f : 0f);
		_flyBoost = InputSystem.actions["Sprint"].IsPressed();

		if (_jumpInput)
			_jumpBufferCounter = jumpBufferTime;
		else
			_jumpBufferCounter -= Time.deltaTime;
	}

	public void UpdateVelocity(ref Vector3 currentVelocity, float deltaTime)
	{
		if (_isRespawning)
		{
			currentVelocity = Vector3.zero;
			return;
		}

		if (_zipLine != null)
		{
			// Go exactly where the zip line holds the player this tick.
			currentVelocity = (_zipLine.RiderPosition - _motor.TransientPosition) / deltaTime;
			return;
		}

		if (_noclip)
		{
			NoclipVelocity(ref currentVelocity, deltaTime);
			return;
		}

		VelocitySet(ref currentVelocity, deltaTime);
	}

	void SetNoclip(bool enabled)
	{
		_noclip = enabled;
		_motor.SetCapsuleCollisionsActivation(!enabled);
		_motor.SetMovementCollisionsSolvingActivation(!enabled);
		_motor.SetGroundSolvingActivation(!enabled);
		_motor.BaseVelocity = Vector3.zero;
		_jumpBufferCounter = 0f;
	}

	// Called by ZipLine when the player grabs its handle.
	public void GrabZipLine(ZipLine zipLine)
	{
		_zipLine = zipLine;
		_jumpBufferCounter = 0f;
		_motor.SetGroundSolvingActivation(false); // or ground snapping keeps the player on the floor
	}

	// Called by ZipLine when it lets go of the player. They keep the speed they had and fall from there.
	public void LetGoOfZipLine()
	{
		_zipLine = null;
		_motor.SetGroundSolvingActivation(!_noclip);
	}

	void NoclipVelocity(ref Vector3 currentVelocity, float dt)
	{
		// Fly where the camera looks. Jump/Crouch go straight up/down, Sprint speeds up.
		Vector3 dir = _inputRot * new Vector3(_moveInput.x, 0f, _moveInput.y) + _motor.CharacterUp * _flyVertical;
		float speed = NoclipSpeed * (_flyBoost ? NoclipBoostMultiplier : 1f);
		Vector3 target = Vector3.ClampMagnitude(dir, 1f) * speed;
		currentVelocity = Vector3.Lerp(currentVelocity, target, 1f - Mathf.Exp(-NoclipSharpness * dt));
	}

	public void UpdateRotation(ref Quaternion currentRotation, float deltaTime)
	{
		if (_isRespawning)
			return;

		Vector3 forward = Vector3.ProjectOnPlane(_inputRot * Vector3.forward, _motor.CharacterUp);
		if (forward != Vector3.zero)
			currentRotation = Quaternion.LookRotation(forward, _motor.CharacterUp);
	}

	void VelocitySet(ref Vector3 currentVelocity, float dt)
	{
		Vector3 inputDir = new Vector3(_moveInput.x, 0f, _moveInput.y);
		inputDir = Quaternion.Euler(0, _inputRot.eulerAngles.y, 0) * inputDir;
		inputDir = Vector3.ClampMagnitude(inputDir, 1f);

		if (_motor.GroundingStatus.IsStableOnGround)
		{
			bool hasSupportBelow = _motor.GroundingStatus.GroundNormal != Vector3.zero;

			if (hasSupportBelow)
			{
				currentVelocity = _motor.GetDirectionTangentToSurface(currentVelocity, _motor.GroundingStatus.GroundNormal) * currentVelocity.magnitude;
			}

			Vector3 reorientedInput = _motor.GetDirectionTangentToSurface(inputDir, _motor.GroundingStatus.GroundNormal);
			Vector2 target = new Vector2(reorientedInput.x, reorientedInput.z);
			Vector2 horivel = new Vector2(currentVelocity.x, currentVelocity.z);

			if (_jumpBufferCounter > 0f)
			{
				OnJump?.Invoke();
				_motor.ForceUnground(0.2f);
				_jumpBufferCounter = 0f;
				currentVelocity = currentVelocity - Vector3.Project(currentVelocity, _motor.CharacterUp);
				currentVelocity += _motor.CharacterUp * jumpHeight;
				horivel = MoveAir(target, horivel, dt);
			}
			else
			{
				horivel = MoveGround(target, horivel, dt);
			}

			currentVelocity = new Vector3(horivel.x, currentVelocity.y, horivel.y);
		}
		else
		{
			// On a slope the player can't stand on, only let them steer sideways along it, so they can't
			// push back up it. Right after leaving the ground this is skipped, except on no-stand surfaces.
			if (_motor.GroundingStatus.FoundAnyGround && (!_isJumpingThisFrame || IsNoStand(_motor.GroundingStatus.GroundCollider)))
			{
				Vector3 perpendicular = Vector3.Cross(Vector3.Cross(_motor.CharacterUp, _motor.GroundingStatus.GroundNormal), _motor.CharacterUp).normalized;
				inputDir = Vector3.ProjectOnPlane(inputDir, perpendicular);
			}

			Vector2 horivel = new Vector2(currentVelocity.x, currentVelocity.z);
			Vector2 target = new Vector2(inputDir.x, inputDir.z);
			horivel = MoveAir(target, horivel, dt);

			currentVelocity.y -= (gravity * gravityMultiplier) * dt;
			currentVelocity = new Vector3(horivel.x, currentVelocity.y, horivel.y);
		}
	}

	Vector2 MoveGround(Vector2 target, Vector2 horivel, float dt)
	{
		var speed = horivel.magnitude;
		if (speed != 0f)
		{
			float drop = speed * friction * dt;
			horivel *= Mathf.Max(speed - drop, 0f) / speed;
		}
		return Accelerate(target, horivel, groundAccel, dt);
	}

	Vector2 MoveAir(Vector2 target, Vector2 horivel, float dt)
	{
		return Accelerate(target, horivel, airAccel, dt);
	}

	Vector2 Accelerate(Vector2 target, Vector2 horivel, float acceleration, float dt)
	{
		float accelVelocity = acceleration * dt;
		float projectedVelocity = Vector2.Dot(target, horivel);
		if (!_motor.GroundingStatus.IsStableOnGround && projectedVelocity >= airSpeed)
		{
			return horivel;
		}
		else
		{
			return horivel + (target * accelVelocity);
		}
	}

	public void BeforeCharacterUpdate(float deltaTime) { }
	public void AfterCharacterUpdate(float deltaTime) { }

	public void PostGroundingUpdate(float deltaTime)
	{
		if (_isRespawning)
			return;

		if (!_motor.LastGroundingStatus.IsStableOnGround && _motor.GroundingStatus.IsStableOnGround)
		{
			OnLand?.Invoke();
			_motor.StepHandling = StepHandlingMethod.Standard;
			_isJumpingThisFrame = false;
		}
		else if (!_motor.GroundingStatus.IsStableOnGround && _motor.LastGroundingStatus.IsStableOnGround)
		{
			_motor.StepHandling = StepHandlingMethod.None;
			_isJumpingThisFrame = true;
		}
	}

	public void TakeDamage(int amount)
	{
		if (_isRespawning || amount <= 0)
			return;

		_health = Mathf.Max(_health - amount, 0);
		if (_health == 0)
			InstantKill();
	}

	public void InstantKill()
	{
		if (_isRespawning)
			return;
		StartCoroutine(RespawnRoutine());
	}

	private IEnumerator RespawnRoutine()
	{
		_isRespawning = true;
		_moveInput = Vector2.zero;
		_jumpInput = false;
		_jumpBufferCounter = 0f;
		_motor.BaseVelocity = Vector3.zero;

		SetPlayerVisibleAndCollidable(false);

		yield return new WaitForSeconds(respawnTime);

		Transform respawnTransform = null;
		if (PlayerSpawner.Instance != null)
			respawnTransform = PlayerSpawner.Instance.spawnPoint;

		Vector3 respawnPosition = respawnTransform != null ? respawnTransform.position : _spawnPosition;
		Quaternion respawnRotation = respawnTransform != null ? respawnTransform.rotation : _spawnRotation;

		_motor.SetPosition(respawnPosition);
		transform.rotation = respawnRotation;
		_inputRot = respawnRotation;
		_motor.BaseVelocity = Vector3.zero;
		_health = maxHealth;

		SetPlayerVisibleAndCollidable(true);
		_isRespawning = false;
	}

	private void SetPlayerVisibleAndCollidable(bool isEnabled)
	{
		for (int i = 0; i < _renderers.Length; i++)
		{
			if (_renderers[i] != null)
				_renderers[i].enabled = isEnabled;
		}

		for (int i = 0; i < _colliders.Length; i++)
		{
			if (_colliders[i] != null)
				_colliders[i].enabled = isEnabled;
		}
	}

	public bool IsColliderValidForCollisions(Collider coll) { return true; }
	public void OnDiscreteCollisionDetected(Collider hitCollider) { }
	public void OnGroundHit(Collider hitCollider, Vector3 hitNormal, Vector3 hitPoint, ref HitStabilityReport hitStabilityReport) { }
	public void OnMovementHit(Collider hitCollider, Vector3 hitNormal, Vector3 hitPoint, ref HitStabilityReport hitStabilityReport) { }
	public void ProcessHitStabilityReport(Collider hitCollider, Vector3 hitNormal, Vector3 hitPoint, Vector3 atCharacterPosition, Quaternion atCharacterRotation, ref HitStabilityReport hitStabilityReport)
	{
		// The motor judges whether the player can stand on something by its slope alone, so surfaces on
		// the no-stand layers are marked unstable here. Unstable surfaces don't hold the player up
		// against gravity, so the player slides off them.
		if (IsNoStand(hitCollider))
		{
			hitStabilityReport.IsStable = false;
			hitStabilityReport.ValidStepDetected = false; // no stepping up onto them either
		}
	}

	bool IsNoStand(Collider coll)
	{
		return (noStandLayers.value & (1 << coll.gameObject.layer)) != 0;
	}
}