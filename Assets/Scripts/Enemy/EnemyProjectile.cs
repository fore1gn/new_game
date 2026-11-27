using UnityEngine;

// A projectile fired by an enemy. It flies in a straight line and damages the player on
// contact. It detects hits with a sphere cast, so the prefab doesn't need a collider or
// Rigidbody (remove them so the player's weapons don't collide with it).
public class EnemyProjectile : MonoBehaviour
{
	[SerializeField] float radius = 0.2f;
	[SerializeField] float lifetime = 5f;
	[Tooltip("Optional effect spawned where the projectile hits something.")]
	[SerializeField] GameObject impactEffect;

	Vector3 _velocity;
	int _damage;
	Transform _owner;
	float _despawnTime;
	bool _launched;

	public static EnemyProjectile Launch(EnemyProjectile prefab, Vector3 origin, Vector3 direction, float speed, int damage, Transform owner)
	{
		direction = direction.sqrMagnitude > 0f ? direction.normalized : owner.forward;

		EnemyProjectile projectile = Instantiate(prefab, origin, Quaternion.LookRotation(direction));
		projectile._velocity = direction * speed;
		projectile._damage = damage;
		projectile._owner = owner;
		projectile._despawnTime = Time.time + projectile.lifetime;
		projectile._launched = true;
		return projectile;
	}

	void Update()
	{
		// Only projectiles fired with Launch() move; a copy sitting in a scene or prefab stays put.
		if (!_launched || PauseMenu.isMenuOpen)
			return;

		if (Time.time >= _despawnTime)
		{
			Destroy(gameObject);
			return;
		}

		Vector3 step = _velocity * Time.deltaTime;
		float distance = step.magnitude;
		if (distance > 0f && Physics.SphereCast(transform.position, radius, step / distance, out RaycastHit hit, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
		{
			bool hitOwner = _owner != null && hit.transform.IsChildOf(_owner);
			if (!hitOwner)
			{
				Player player = hit.collider.GetComponentInParent<Player>();
				if (player != null)
					player.TakeDamage(_damage);

				if (impactEffect != null)
					Instantiate(impactEffect, hit.point, Quaternion.LookRotation(hit.normal));
				Destroy(gameObject);
				return;
			}
		}

		transform.position += step;
	}
}
