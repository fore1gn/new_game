using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public class GrenadeProjectile : MonoBehaviour
{

    [Header("Parameters")] [SerializeField] private float destroyAfter = 0.0f;
    
    [Header("Collision")] [SerializeField] private bool destroyOnContact = true;

    [Header("Rotation")][SerializeField] private Vector3 rotationSpeed = new Vector3(0, 0, 360);

    [Header("Explosion")]
    [SerializeField] private float explosionForce = 20f;
    [SerializeField] private float explosionRadius = 5f;
    [SerializeField] private LayerMask affectedLayers;
    //[SerializeField] private ParticleSystem explosionEffect; //for particles
    [SerializeField] private GameObject explosionEffect; //for prefab

    [Header("Decal")]
    [SerializeField] private DecalProjector explosionDecal;
    [SerializeField] private float decalSize = 2f;
    [SerializeField] private float decalLifetime = 10f;

    [Header("Audio")]
    [SerializeField] private AudioClip explosionSound;
    [SerializeField] private float explosionVolume = 1f;
    [SerializeField] private float audioMaxDistance = 50f;
    
    private Coroutine destructionCoroutine;
    private float timer;
    private bool isPaused = false;
    private Rigidbody rb;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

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

        //decals
        ContactPoint contact = collision.GetContact(0);

        Quaternion randomRotation = Quaternion.AngleAxis(Random.Range(0f, 360f), contact.normal);
        Quaternion decalRotation = randomRotation * Quaternion.LookRotation(-contact.normal);

        DecalProjector decal = Instantiate(explosionDecal, contact.point + contact.normal * 0.01f, decalRotation);

        decal.size = new Vector3(decalSize, decalSize, 1f);
        Destroy(decal.gameObject, decalLifetime);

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
            
                motor.ForceUnground();
                motor.BaseVelocity = launchDirection * explosionForce * falloff;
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
            //ParticleSystem effect = Instantiate(explosionEffect, transform.position, Quaternion.identity);
            //effect.Play();
            //Destroy(effect.gameObject, effect.main.duration);\

            //for prefab vfx
            GameObject effect = Instantiate(explosionEffect, transform.position, Quaternion.FromToRotation(Vector3.up, collision.contacts[0].normal));
            Destroy(effect, 0.8f);
        }
        
        if (destroyOnContact) {
            Destroy(gameObject);
        }
    }
    
    private void FixedUpdate() {
        // Rotate through the Rigidbody so interpolation stays intact.
        // Writing to transform here would teleport the body and reset interpolation.
        rb.MoveRotation(rb.rotation * Quaternion.Euler(rotationSpeed * Time.fixedDeltaTime));
    }
}