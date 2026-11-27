// Runs up to the player and hits them. Dies in 2 hits.
public class GroundMelee : GroundEnemy
{
	protected override int MaxHits => 2;

	protected override void Attack(Player target)
	{
		target.TakeDamage(damage);
	}
}
