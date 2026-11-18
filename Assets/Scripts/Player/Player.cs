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

	[Header("Respawn")]
	[SerializeField] private float respawnTime = 3f;

	[Header("Movement")]
	[SerializeField] float gravity = 40f;
	[SerializeField] float gravityMultiplier = 1.025f;
	public float groundAccel = 130f;
	[SerializeField] float airAccel = 50f;
	[SerializeField] float airSpeed = 1f;
	[SerializeField] float friction = 12f;
	[SerializeField] float jumpHeight = 12f;
	[SerializeField] float jumpBufferTime = 0.2f;

	public event Action OnJump;
	public event Action OnLand;
	public float Speed => _motor.Velocity.magnitude;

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

	void Awake()
	{
		_motor = GetComponent<KinematicCharacterMotor>();
		// Assign in Awake (not Start): the motor registers with KinematicCharacterSystem on
		// instantiate, and the system's FixedUpdate can tick before this object's Start runs.
		_motor.CharacterController = this;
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
			_jumpInput = false;
			if (playerUI != null)
				playerUI.SetSpeed(0f);
			return;
		}

		if (PauseMenu.isMenuOpen)
		{
			_moveInput = Vector2.zero;
			return;
		}

		UpdateInput();
		playerUI.SetSpeed(Speed);
	}

	void UpdateInput()
	{
		_moveInput = InputSystem.actions["Move"].ReadValue<Vector2>();
		_jumpInput = InputSystem.actions["Jump"].WasPressedThisFrame() || Mouse.current.scroll.y.ReadValue() < -0.1f;
		_inputRot = mainCamera.transform.rotation;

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

		VelocitySet(ref currentVelocity, deltaTime);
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
			if (!_isJumpingThisFrame && _motor.GroundingStatus.FoundAnyGround)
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
	public void ProcessHitStabilityReport(Collider hitCollider, Vector3 hitNormal, Vector3 hitPoint, Vector3 atCharacterPosition, Quaternion atCharacterRotation, ref HitStabilityReport hitStabilityReport) { }
}