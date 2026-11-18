using UnityEngine;

public class Wall : MonoBehaviour
{
    public int maxHits = 3;
    private int hitCount = 0;

    public void TakeHit()
    {
        hitCount++;
        if (hitCount >= maxHits)
            Destroy(gameObject);
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.layer == LayerMask.NameToLayer("Projectile"))
            TakeHit();
    }
}