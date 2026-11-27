using System;
using UnityEngine;

// Base class for every enemy. The player's weapons look for this component with
// GetComponent<Enemy>() on the collider they hit (tagged "Enemy"), so keep it on the same
// GameObject as the enemy's collider.
public abstract class Enemy : MonoBehaviour
{
	[Header("Aggro")]
	[Tooltip("The enemy starts fighting when the player comes this close to it.")]
	[SerializeField] protected float aggroRadius = 15f;
	[Tooltip("The enemy gives up and goes home when the player is this far from the enemy's starting point.")]
	[SerializeField] protected float leashRadius = 30f;

	[Header("Attack")]
	[SerializeField] protected int damage = 1;
	[SerializeField] protected float attackRange = 2.5f;
	[SerializeField] protected float attackCooldown = 1.5f;
	[Tooltip("Delay between getting in range and the first attack, so the player can react.")]
	[SerializeField] protected float attackWindup = 0.4f;

	public event Action<Enemy> Died;

	public bool IsDead { get; private set; }
	public bool IsAggroed { get; private set; }

	// Number of hits that kill this enemy. Every weapon hit counts as one.
	protected abstract int MaxHits { get; }

	protected Vector3 HomePosition { get; private set; }

	// Center of this enemy's collider, or its pivot if it has none.
	protected Vector3 Center => _collider != null && _collider.enabled ? _collider.bounds.center : transform.position;

	int _hits;
	bool _wasInAttackRange;
	float _nextAttackTime;
	Collider _collider;

	static Player s_player;
	static CapsuleCollider s_playerCapsule;
	static int s_searchFrame = -1;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	static void ResetStatics()
	{
		s_player = null;
		s_playerCapsule = null;
		s_searchFrame = -1;
	}

	protected virtual void Awake()
	{
		// Most of the player's weapons only damage objects tagged "Enemy".
		if (!CompareTag("Enemy"))
			gameObject.tag = "Enemy";

		HomePosition = transform.position;
		_collider = GetComponent<Collider>();
	}

	// ---- Damage (called by the player's weapons) ----

	public virtual void TakeDamage() => RegisterHit();

	public virtual void OnMeleeHit() => RegisterHit();

	// Returns true if this hit killed the enemy.
	public virtual bool RegisterHit()
	{
		if (IsDead)
			return false;

		_hits++;
		if (_hits >= MaxHits)
		{
			Die();
			return true;
		}

		// Getting hit pulls the enemy into the fight even if the player is outside its aggro radius.
		if (Target != null && PlayerInsideLeash(TargetCenter))
			IsAggroed = true;
		return false;
	}

	public virtual void InstantKill()
	{
		if (!IsDead)
			Die();
	}

	protected virtual void Die()
	{
		IsDead = true;
		IsAggroed = false;
		Died?.Invoke(this);
		Destroy(gameObject);
	}

	// ---- Target ----

	// The player, or null when there is nobody to fight (not spawned yet, or respawning).
	protected static Player Target
	{
		get
		{
			// The player is spawned at runtime, so look it up lazily (at most once per frame).
			if (s_player == null && s_searchFrame != Time.frameCount)
			{
				s_searchFrame = Time.frameCount;
				s_player = FindAnyObjectByType<Player>();
				s_playerCapsule = s_player != null ? s_player.GetComponent<CapsuleCollider>() : null;
			}

			if (s_player == null || !s_player.isActiveAndEnabled || Player._isRespawning)
				return null;
			return s_player;
		}
	}

	// Center of the player's body. Only valid while Target is not null.
	protected static Vector3 TargetCenter =>
		s_playerCapsule != null ? s_playerCapsule.bounds.center : s_player.transform.position + Vector3.up;

	// Updates aggro for this frame. Returns the player while the enemy should be fighting, otherwise null.
	protected Player UpdateAggro()
	{
		Player target = Target;
		if (target == null)
		{
			IsAggroed = false;
			return null;
		}

		Vector3 targetCenter = TargetCenter;
		if (IsAggroed)
		{
			if (!PlayerInsideLeash(targetCenter))
				IsAggroed = false;
		}
		else if (Vector3.Distance(Center, targetCenter) <= aggroRadius && PlayerInsideLeash(targetCenter))
		{
			IsAggroed = true;
		}

		return IsAggroed ? target : null;
	}

	bool PlayerInsideLeash(Vector3 targetCenter) => Vector3.Distance(HomePosition, targetCenter) <= leashRadius;

	// True when nothing solid is between `from` and the player.
	protected bool HasLineOfSight(Vector3 from)
	{
		Vector3 toTarget = TargetCenter - from;
		float distance = toTarget.magnitude;
		if (distance < 0.01f)
			return true;

		if (!Physics.Raycast(from, toTarget / distance, out RaycastHit hit, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
			return true;
		return hit.collider.GetComponentInParent<Player>() != null;
	}

	// ---- Attack timing ----

	// Call once per frame. Returns true on the frames an attack should happen:
	// attackWindup after first getting in range, then every attackCooldown while still in range.
	protected bool AttackReady(bool inRange)
	{
		if (!inRange)
		{
			_wasInAttackRange = false;
			return false;
		}

		if (!_wasInAttackRange)
		{
			_wasInAttackRange = true;
			_nextAttackTime = Mathf.Max(_nextAttackTime, Time.time + attackWindup);
		}

		if (Time.time < _nextAttackTime)
			return false;

		_nextAttackTime = Time.time + attackCooldown;
		return true;
	}

	// Turns (yaw only) toward a point.
	protected void FaceTowards(Vector3 point, float degreesPerSecond)
	{
		Vector3 direction = point - transform.position;
		direction.y = 0f;
		if (direction.sqrMagnitude < 0.0001f)
			return;

		Quaternion look = Quaternion.LookRotation(direction);
		transform.rotation = Quaternion.RotateTowards(transform.rotation, look, degreesPerSecond * Time.deltaTime);
	}

	protected virtual void OnDrawGizmosSelected()
	{
		Vector3 home = Application.isPlaying ? HomePosition : transform.position;

		Gizmos.color = Color.yellow;
		Gizmos.DrawWireSphere(transform.position, aggroRadius);
		Gizmos.color = Color.cyan;
		Gizmos.DrawWireSphere(home, leashRadius);
		Gizmos.color = Color.red;
		Gizmos.DrawWireSphere(transform.position, attackRange);
	}
}
