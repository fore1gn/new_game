using System.Collections;
using UnityEngine;

public class RocketProjectile : MonoBehaviour
{

    [Header("Parameters")] [SerializeField] private float destroyAfter = 0.0f;

    [Header("Collision")] [SerializeField] private bool destroyOnContact = true;

    [Header("Explosion")]
    [SerializeField] private float explosionForce = 20f;
    [SerializeField] private float explosionRadius = 5f;
    [Tooltip("Scales only the upward part of the launch on the player (the rocket jump). 1 = old behaviour. Jump height grows with the square of this, so 1.5 goes about 2.25x as high.")]
    [SerializeField] private float upwardMultiplier = 1.5f;
    [SerializeField] private LayerMask affectedLayers;
    [SerializeField] private ParticleSystem explosionEffect; //for particles
    //[SerializeField] private GameObject explosionEffect; //for prefab

    [Header("Audio")]
    [SerializeField] private AudioClip explosionSound;
    [SerializeField] private float explosionVolume = 1f;
    [SerializeField] private float audioMaxDistance = 50f;
    
    private Coroutine destructionCoroutine;
    private float timer;
    private bool isPaused = false;

    private void Start()
    {
        StartDestruction();
    }

    public void StartDestruction()
    {
        if (destructionCoroutine != null)
        {
            StopCoroutine(destructionCoroutine);
        }

        timer = 0f;
        isPaused = false;
        destructionCoroutine = StartCoroutine(DestroyAfterDelayCoroutine());
    }

    public void StopDestruction()
    {
        isPaused = true;
        StopCoroutine(destructionCoroutine);
    }

    private IEnumerator DestroyAfterDelayCoroutine()
    {
        while (timer < destroyAfter)
        {
            if (!isPaused)
            {
                timer += Time.deltaTime;
            }

            yield return null;
        }

        Destroy(gameObject);
    }

    private bool hasCollided = false;

    private void OnCollisionEnter(Collision collision) 
    {   
        if (hasCollided) return;
        hasCollided = true;
    
        // Handle enemy damage
        if (collision.gameObject.CompareTag("Enemy")) 
        {
            Enemy enemy = collision.gameObject.GetComponent<Enemy>();
            if (enemy != null) {
                enemy.TakeDamage();
            }
        }
    
        // Apply explosion force to nearby objects
        Collider[] colliders = Physics.OverlapSphere(transform.position, explosionRadius, affectedLayers);
        foreach (Collider nearbyObject in colliders) {
            KinematicCharacterController.KinematicCharacterMotor motor = nearbyObject.GetComponent<KinematicCharacterController.KinematicCharacterMotor>();
            if (motor != null) 
            {
                Vector3 direction = (nearbyObject.transform.position - transform.position);
                direction.y = 0; // Flatten horizontal component
                direction = direction.normalized;
            
                float distance = Vector3.Distance(transform.position, nearbyObject.transform.position);
                float falloff = 1 - (distance / explosionRadius);
            
                // Add upward bias
                Vector3 launchDirection = (direction + Vector3.up).normalized;
            
                Vector3 launchVelocity = launchDirection * explosionForce * falloff;
                launchVelocity.y *= upwardMultiplier; // horizontal push stays the same

                motor.ForceUnground();
                motor.BaseVelocity = launchVelocity;
            }
        }
    
        if (explosionSound != null)
        {
            GameObject audioObj = new GameObject("ExplosionAudio");
            audioObj.transform.position = transform.position;
            AudioSource source = audioObj.AddComponent<AudioSource>();
            source.clip = explosionSound;
            source.volume = explosionVolume;
            source.spatialBlend = 1f; //3D sound
            source.minDistance = 9f;
            source.maxDistance = audioMaxDistance;
            source.rolloffMode = AudioRolloffMode.Logarithmic;
            source.Play();
            Destroy(audioObj, explosionSound.length);
        }
        
        if (explosionEffect != null)
        {
            //for particle system
            ParticleSystem effect = Instantiate(explosionEffect, transform.position, Quaternion.identity);
            effect.Play();
            Destroy(effect.gameObject, effect.main.duration);

            //for prefab vfx
            //GameObject effect = Instantiate(explosionEffect, transform.position, Quaternion.FromToRotation(Vector3.up, collision.contacts[0].normal));
            //Destroy(effect, 0.8f);
        }
        
        if (destroyOnContact) {
            Destroy(gameObject);
        }
    }
}