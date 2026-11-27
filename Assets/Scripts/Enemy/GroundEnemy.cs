using UnityEngine;
using UnityEngine.AI;

// An enemy that walks on the NavMesh. It waits at its starting point, chases the player once
// they come within aggroRadius, stops to attack when it can, and walks back home when the
// player leaves leashRadius.
[RequireComponent(typeof(NavMeshAgent))]
public abstract class GroundEnemy : Enemy
{
	[Header("Movement")]
	[Tooltip("Degrees per second the enemy turns to face the player while attacking.")]
	[SerializeField] float turnSpeed = 360f;
	[Tooltip("Seconds between path updates.")]
	[SerializeField] float repathInterval = 0.2f;

	protected NavMeshAgent Agent { get; private set; }

	float _nextRepathTime;
	bool _warnedNoNavMesh;

	protected override void Awake()
	{
		base.Awake();
		Agent = GetComponent<NavMeshAgent>();
	}

	protected virtual void Update()
	{
		if (IsDead)
			return;

		if (!Agent.isOnNavMesh)
		{
			if (!_warnedNoNavMesh)
			{
				Debug.LogWarning($"{name} is not on a NavMesh, so it can't move. Bake a NavMesh under it.", this);
				_warnedNoNavMesh = true;
			}
			return;
		}

		if (PauseMenu.isMenuOpen)
		{
			Agent.isStopped = true;
			return;
		}

		Player target = UpdateAggro();
		if (target == null)
		{
			AttackReady(false);
			Agent.updateRotation = true;
			MoveTo(HomePosition);
			return;
		}

		bool canAttack = CanAttackFromHere();
		if (ShouldStopMoving(canAttack))
			Agent.isStopped = true;
		else
			MoveTo(target.transform.position);

		// Face the player while attacking; otherwise the agent turns toward where it's walking.
		Agent.updateRotation = !canAttack;
		if (canAttack)
			FaceTowards(TargetCenter, turnSpeed);

		if (AttackReady(canAttack))
			Attack(target);
	}

	// Whether the enemy can attack from where it is now. Called only while it has a target.
	protected virtual bool CanAttackFromHere() => Vector3.Distance(Center, TargetCenter) <= attackRange;

	// Whether the enemy should stand still this frame. By default it stops as soon as it can attack.
	protected virtual bool ShouldStopMoving(bool canAttack) => canAttack;

	protected abstract void Attack(Player target);

	void MoveTo(Vector3 destination)
	{
		Agent.isStopped = false;
		if (Time.time < _nextRepathTime)
			return;
		_nextRepathTime = Time.time + repathInterval;

		// The player can be in the air (jumping), so path to the closest point on the NavMesh.
		// If there is none nearby, keep the current path.
		if (NavMesh.SamplePosition(destination, out NavMeshHit hit, 5f, Agent.areaMask))
			Agent.SetDestination(hit.position);
	}
}
