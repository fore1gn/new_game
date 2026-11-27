using UnityEngine;

// Chases the player and shoots whenever it has a clear shot within attackRange, including
// while moving. It stops once it is within keepDistance. Dies in 2 hits.
public class GroundRanged : GroundEnemy
{
	[Header("Positioning")]
	[Tooltip("The enemy keeps walking toward the player, shooting as it goes, until it is this close and has a clear shot.")]
	[SerializeField] float keepDistance = 8f;

	[Header("Projectile")]
	[SerializeField] EnemyProjectile projectilePrefab;
	[Tooltip("Where projectiles spawn. Leave empty to use the enemy's center.")]
	[SerializeField] Transform muzzle;
	[SerializeField] float projectileSpeed = 20f;

	protected override int MaxHits => 2;

	Vector3 MuzzlePosition => muzzle != null ? muzzle.position : Center;

	protected override bool CanAttackFromHere() => base.CanAttackFromHere() && HasLineOfSight(MuzzlePosition);

	protected override bool ShouldStopMoving(bool canAttack) =>
		canAttack && Vector3.Distance(Center, TargetCenter) <= keepDistance;

	protected override void Attack(Player target)
	{
		if (projectilePrefab == null)
		{
			Debug.LogWarning($"{name} has no projectile prefab assigned.", this);
			return;
		}
		EnemyProjectile.Launch(projectilePrefab, MuzzlePosition, TargetCenter - MuzzlePosition, projectileSpeed, damage, transform);
	}

	// Ranged defaults, applied when the component is added in the editor (or reset from its menu).
	void Reset()
	{
		attackRange = 15f;
		attackCooldown = 2f;
		attackWindup = 0.5f;
	}
}
