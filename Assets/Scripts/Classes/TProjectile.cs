using UnityEngine;
using KinematicCharacterController;

public class TProjectile : MonoBehaviour
{
    public Transform player;
    public System.Action OnProjectileCollision;

    void Start()
    {
        Debug.Log("Projectile spawned. Player assigned: " + (player != null));
    }

    void OnCollisionEnter(Collision collision)
    {
        Debug.Log("Projectile hit: " + collision.gameObject.name);

        if (player != null)
        {
            KinematicCharacterMotor motor = player.GetComponent<KinematicCharacterMotor>();
            if (motor != null)
            {
                motor.SetPosition(transform.position);
            }
            else
            {
                player.position = transform.position;
            }
        }

        OnProjectileCollision?.Invoke();

        Destroy(gameObject);
    }
}