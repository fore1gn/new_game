using UnityEngine;

public class StickyProjectile : MonoBehaviour
{
    [Tooltip("A sticky that hasn't landed after this many seconds is removed, so the launcher can fire a new one.")]
    [SerializeField] private float unlandedLifetime = 5f;

    [Header("Explosion")]
    [SerializeField] private float explosionForce = 35f;
    [SerializeField] private float explosionRadius = 3f;
    [Tooltip("Launch angle above horizontal once you're 1 m or more from the sticky. 90 = straight up.")]
    [SerializeField] private float launchAngle = 45f;
    [SerializeField] private LayerMask affectedLayers;
    [SerializeField] private ParticleSystem explosionEffect; //for particles
    //[SerializeField] private GameObject explosionEffect; //for prefab

    [Header("Audio")]
    [SerializeField] private AudioClip explosionSound;
    [SerializeField] private float explosionVolume = 1f;

    private Rigidbody rb;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    private void Start()
    {
        Invoke(nameof(RemoveIfNotLanded), unlandedLifetime);
    }

    private void RemoveIfNotLanded()
    {
        if (!rb.isKinematic)
            Destroy(gameObject);
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (rb.isKinematic) return;

        // Stick to whatever we hit
        rb.isKinematic = true;
        transform.SetParent(collision.transform);
    }

    // Returns false (and does nothing) if the sticky hasn't landed yet.
    public bool Detonate()
    {
        if (!rb.isKinematic) return false;

        // Knock back characters and damage enemies. The player is only pushed, never damaged.
        Collider[] colliders = Physics.OverlapSphere(transform.position, explosionRadius, affectedLayers);
        foreach (Collider nearbyObject in colliders)
        {
            KinematicCharacterController.KinematicCharacterMotor motor = nearbyObject.GetComponent<KinematicCharacterController.KinematicCharacterMotor>();
            if (motor != null)
            {
                // Same power anywhere in the radius. Launch horizontally away from the sticky at launchAngle;
                // within 1 m of being right on top, blend toward straight up so small offsets don't flip direction.
                Vector3 away = nearbyObject.bounds.center - transform.position;
                away.y = 0;
                float angle = Mathf.Lerp(90f, launchAngle, Mathf.Clamp01(away.magnitude)) * Mathf.Deg2Rad;
                Vector3 launchDirection = away.normalized * Mathf.Cos(angle) + Vector3.up * Mathf.Sin(angle);

                motor.ForceUnground();
                motor.BaseVelocity = launchDirection * explosionForce;
            }

            Enemy enemy = nearbyObject.GetComponent<Enemy>();
            if (enemy != null)
                enemy.TakeDamage();
        }

        if (explosionEffect != null)
        {
            //for particle system
            ParticleSystem effect = Instantiate(explosionEffect, transform.position, Quaternion.identity);
            effect.Play();
            Destroy(effect.gameObject, effect.main.duration);

            //for prefab vfx
            //Destroy(Instantiate(explosionEffect, transform.position, Quaternion.identity), 0.8f);
        }

        if (explosionSound != null)
            AudioSource.PlayClipAtPoint(explosionSound, transform.position, explosionVolume);

        Destroy(gameObject);
        return true;
    }
}
