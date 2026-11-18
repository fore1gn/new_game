using System.Collections;
using UnityEngine;

public class ShotgunJump : MonoBehaviour
{

    [Header("Parameters")] [Tooltip("How much time to destroy this object after it is dropped")] [SerializeField]
    private float destroyAfter = 0.0f;

    [Header("Collision")] [SerializeField] private bool destroyOnContact = true;

    [Header("Explosion")]
    [SerializeField] private float explosionForce = 40f;
    [SerializeField] private float explosionRadius = 5f;
    [SerializeField] private LayerMask affectedLayers;
    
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
    
        if (destroyOnContact) {
            Destroy(gameObject);
        }
    }
}