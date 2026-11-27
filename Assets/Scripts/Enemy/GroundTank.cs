using UnityEngine;
using UnityEngine.AI;

// Slow, tough melee enemy that hits harder. Dies in 4 hits.
public class GroundTank : GroundMelee
{
	protected override int MaxHits => 4;

	// Tank defaults, applied when the component is added in the editor (or reset from its menu).
	void Reset()
	{
		damage = 2;
		attackRange = 3f;
		attackCooldown = 2.5f;
		attackWindup = 0.7f;
		if (TryGetComponent(out NavMeshAgent agent))
			agent.speed = 2f;
	}
}
