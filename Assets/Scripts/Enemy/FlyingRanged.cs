using UnityEngine;

// Flies toward the player, then hovers at a distance and shoots. It doesn't use the NavMesh:
// it flies in straight lines, slides along walls, and stops if it can't get past them.
// Dies in 1 hit.
[RequireComponent(typeof(Rigidbody))]
public class FlyingRanged : Enemy
{
	[Header("Flight")]
	[SerializeField] float moveSpeed = 6f;
	[Tooltip("Horizontal distance the enemy keeps from the player while attacking.")]
	[SerializeField] float holdDistance = 10f;
	[Tooltip("How far above the player the enemy hovers while attacking.")]
	[SerializeField] float holdHeight = 4f;
	[SerializeField] float turnSpeed = 360f;
	[Tooltip("Size used to keep the enemy from flying through walls.")]
	[SerializeField] float bodyRadius = 0.5f;

	[Header("Projectile")]
	[SerializeField] EnemyProjectile projectilePrefab;
	[Tooltip("Where projectiles spawn. Leave empty to use the enemy's center.")]
	[SerializeField] Transform muzzle;
	[SerializeField] float projectileSpeed = 20f;

	protected override int MaxHits => 1;

	Vector3 MuzzlePosition => muzzle != null ? muzzle.position : Center;

	protected override void Awake()
	{
		base.Awake();
		// Moved by this script. Kinematic so gravity and explosions don't push it around.
		Rigidbody rb = GetComponent<Rigidbody>();
		rb.isKinematic = true;
		rb.useGravity = false;
	}

	void Update()
	{
		if (IsDead || PauseMenu.isMenuOpen)
			return;

		Player target = UpdateAggro();
		if (target == null)
		{
			AttackReady(false);
			FlyTowards(HomePosition);
			FaceTowards(HomePosition, turnSpeed);
			return;
		}

		// Hover at holdDistance from the player, on the side the enemy is already on.
		Vector3 targetCenter = TargetCenter;
		Vector3 away = transform.position - targetCenter;
		away.y = 0f;
		if (away.sqrMagnitude < 0.01f)
			away = -transform.forward;
		Vector3 holdPoint = targetCenter + away.normalized * holdDistance + Vector3.up * holdHeight;

		FlyTowards(holdPoint);
		FaceTowards(targetCenter, turnSpeed);

		bool inRange = Vector3.Distance(Center, targetCenter) <= attackRange && HasLineOfSight(MuzzlePosition);
		if (AttackReady(inRange))
			Fire();
	}

	void Fire()
	{
		if (projectilePrefab == null)
		{
			Debug.LogWarning($"{name} has no projectile prefab assigned.", this);
			return;
		}
		EnemyProjectile.Launch(projectilePrefab, MuzzlePosition, TargetCenter - MuzzlePosition, projectileSpeed, damage, transform);
	}

	void FlyTowards(Vector3 point)
	{
		Vector3 toPoint = point - transform.position;
		float distance = toPoint.magnitude;
		if (distance < 0.05f)
			return;

		float step = Mathf.Min(moveSpeed * Time.deltaTime, distance);
		Vector3 direction = toPoint / distance;

		if (IsBlocked(direction, step, out RaycastHit hit))
		{
			// Slide along whatever is in the way; stop if that is blocked too.
			direction = Vector3.ProjectOnPlane(direction, hit.normal).normalized;
			if (direction == Vector3.zero || IsBlocked(direction, step, out _))
				return;
		}

		transform.position += direction * step;
	}

	bool IsBlocked(Vector3 direction, float distance, out RaycastHit hit)
	{
		if (!Physics.SphereCast(transform.position, bodyRadius, direction, out hit, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
			return false;
		// Don't treat the player or this enemy's own colliders as walls.
		return hit.collider.GetComponentInParent<Player>() == null && !hit.transform.IsChildOf(transform);
	}

	// Flying defaults, applied when the component is added in the editor (or reset from its menu).
	void Reset()
	{
		aggroRadius = 20f;
		attackRange = 18f;
		attackCooldown = 2f;
		attackWindup = 0.5f;
	}
}
