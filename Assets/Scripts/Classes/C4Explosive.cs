using UnityEngine;
using System.Collections.Generic;

public class C4Explosive : MonoBehaviour
{
    [Header("Explosion")]
    public float explosionRadius = 5f;
    public float explosionForce = 700f;
    //[SerializeField] private ParticleSystem explosionEffect; //for particles
    [SerializeField] private GameObject explosionEffect; //for prefabs
    [SerializeField] private LayerMask lineOfSightMask = ~0;
    [SerializeField] private float lineOfSightOriginOffset = 0.05f;
    [SerializeField] private float pointBlankKillRadius = 1.25f;

    [Header("Audio")]
    public AudioClip explosionSound;
    public float explosionVolume = 1f;

    private Rigidbody rb;
    public bool stuck = false;
    private Player ownerPlayer;
    private Vector3 surfaceNormal;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    public void SetOwner(Player owner)
    {
        ownerPlayer = owner;
    }

    private void OnCollisionEnter(Collision collision)
    {
        stuck = true;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.isKinematic = true;

        ContactPoint contact = collision.contacts[0];
        surfaceNormal = contact.normal; // cache BEFORE parenting
        transform.position = contact.point;
        transform.rotation = Quaternion.LookRotation(contact.normal);

        transform.SetParent(collision.transform);
    }

    public void Explode()
    {
        if (!stuck) return;

        if (explosionEffect != null)
        {
            //for particle system
            //ParticleSystem effect = Instantiate(explosionEffect, transform.position, Quaternion.identity);
            //effect.Play();
            //Destroy(effect.gameObject, effect.main.duration);

            //for prefab vfx
            if (explosionEffect != null)
            {
                GameObject effect = Instantiate(explosionEffect, transform.position, Quaternion.FromToRotation(Vector3.up, surfaceNormal));
                Destroy(effect, 2.5f); // adjust duration to match your prefab's lifetime
            }
        }

        Vector3 explosionOrigin = transform.position + (transform.forward * lineOfSightOriginOffset);
        Collider[] hits = Physics.OverlapSphere(explosionOrigin, explosionRadius);
        HashSet<Enemy> alreadyProcessedEnemies = new HashSet<Enemy>();
        bool ownerKilled = false;

        foreach (Collider hit in hits)
        {
            Rigidbody hitRb = hit.GetComponent<Rigidbody>();
            if (hitRb != null)
                hitRb.AddExplosionForce(explosionForce, explosionOrigin, explosionRadius);

            Enemy enemy = hit.GetComponentInParent<Enemy>();
            if (enemy != null && !alreadyProcessedEnemies.Contains(enemy) && ShouldKillTarget(explosionOrigin, hit, enemy.transform))
            {
                enemy.InstantKill();
                alreadyProcessedEnemies.Add(enemy);
            }

            if (ownerPlayer != null && !ownerKilled)
            {
                Player hitPlayer = hit.GetComponentInParent<Player>();
                if (hitPlayer == ownerPlayer && ShouldKillTarget(explosionOrigin, hit, ownerPlayer.transform))
                {
                    ownerPlayer.InstantKill();
                    ownerKilled = true;
                }
            }
        }

        if (explosionSound != null)
        {
            GameObject soundObj = new GameObject("ExplosionSFX");
            soundObj.transform.position = transform.position;
            AudioSource src = soundObj.AddComponent<AudioSource>();
            src.clip = explosionSound;
            src.volume = explosionVolume;
            src.spatialBlend = 1f;
            src.rolloffMode = AudioRolloffMode.Linear;
            src.minDistance = 9f;
            src.maxDistance = 120f;
            src.Play();
            Destroy(soundObj, explosionSound.length);
        }

        Destroy(gameObject);
    }

    private bool ShouldKillTarget(Vector3 origin, Collider targetCollider, Transform targetRoot)
    {
        Vector3 closestPoint = targetCollider.ClosestPoint(origin);
        float closestDistance = Vector3.Distance(origin, closestPoint);

        // Very close targets should still die even with tiny cover/edge occlusion.
        if (closestDistance <= pointBlankKillRadius)
            return true;

        return HasLineOfSightToTarget(origin, targetCollider, targetRoot);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, explosionRadius);

        Gizmos.color = new Color(1f, 0.6f, 0f, 0.8f);
        Gizmos.DrawWireSphere(transform.position, pointBlankKillRadius);
    }

    private bool HasLineOfSightToTarget(Vector3 origin, Collider targetCollider, Transform targetRoot)
    {
        Bounds bounds = targetCollider.bounds;
        Vector3 center = bounds.center;
        Vector3 extents = bounds.extents;

        Vector3 toTarget = center - origin;
        if (toTarget.sqrMagnitude <= 0.0001f)
            return true;

        toTarget.Normalize();
        Vector3 side = Vector3.Cross(Vector3.up, toTarget);
        if (side.sqrMagnitude <= 0.0001f)
            side = Vector3.right;
        side.Normalize();

        float sideOffset = Mathf.Max(extents.x, extents.z) * 0.9f;
        float verticalOffset = extents.y * 0.9f;
        float depthOffset = extents.z * 0.9f;

        Vector3[] targetPoints = new Vector3[]
        {
            targetCollider.ClosestPoint(origin),
            center,
            center + Vector3.up * verticalOffset,
            center - Vector3.up * verticalOffset,
            center + side * sideOffset,
            center - side * sideOffset,
            center + toTarget * depthOffset,
            center - toTarget * depthOffset
        };

        for (int i = 0; i < targetPoints.Length; i++)
        {
            if (HasLineOfSightToPoint(origin, targetPoints[i], targetRoot))
                return true;
        }

        return false;
    }

    private bool HasLineOfSightToPoint(Vector3 origin, Vector3 targetPoint, Transform targetRoot)
    {
        Vector3 direction = targetPoint - origin;
        float distance = direction.magnitude;
        if (distance <= 0.001f)
            return true;

        direction /= distance;
        RaycastHit[] rayHits = Physics.RaycastAll(origin, direction, distance, lineOfSightMask, QueryTriggerInteraction.Ignore);
        if (rayHits.Length == 0)
            return true;

        System.Array.Sort(rayHits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (RaycastHit rayHit in rayHits)
        {
            Collider hitCollider = rayHit.collider;
            if (hitCollider == null)
                continue;

            if (hitCollider.transform.IsChildOf(transform))
                continue;

            if (hitCollider.transform.IsChildOf(targetRoot))
                return true;

            return false;
        }

        return true;
    }
}

