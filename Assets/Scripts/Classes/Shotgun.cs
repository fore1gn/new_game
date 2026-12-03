using UnityEngine;

// No reloading: fires straight from the player's AmmoInventory, so ammo pickups refill it.
// A shot that hits an enemy gives its bullet back, a miss loses it, and a kill gives one extra bullet.
public class Shotgun : MonoBehaviour
{
    //gun stats
    public AmmoType ammoType = AmmoType.Shell;
    public float range = 50f;
    public float fireRate = 0.5f;

    //jump projectile
    public GameObject grenadeProjectile;
    public float projectileSpeed = 30f;
    public Transform firePoint;
    public Camera playerCamera;

    public PlayerUI playerUI;

    private AmmoInventory ammoInventory;
    private float nextFireTime = 0f;

    void Awake()
    {
        ammoInventory = GetComponentInParent<AmmoInventory>();
    }

    void OnEnable()
    {
        UpdateAmmoUI();
    }

    void Update()
    {
        if (GameState.InputBlocked) return;

        if (Input.GetButtonDown("Fire1") && ammoInventory.Get(ammoType) > 0 && Time.time >= nextFireTime)
            Shoot();

        if (Input.GetButtonDown("Fire2"))
            ShootProjectile();

        UpdateAmmoUI(); // every frame, so pickups show up while equipped
    }

    void Shoot()
    {
        ammoInventory.Take(ammoType, 1);
        nextFireTime = Time.time + fireRate;

        Ray ray = playerCamera.ScreenPointToRay(new Vector3(Screen.width / 2, Screen.height / 2, 0));
        if (Physics.Raycast(ray, out RaycastHit hit, range) && hit.collider.CompareTag("Enemy"))
        {
            Enemy enemy = hit.collider.GetComponent<Enemy>();
            if (enemy != null)
            {
                ammoInventory.Add(ammoType, 1); // hit: bullet restored
                if (enemy.RegisterHit())
                    ammoInventory.Add(ammoType, 1); // kill: one extra bullet (up to the carry limit)
            }
        }
    }

    void ShootProjectile()
    {
        if (ammoInventory.Take(ammoType, 1) == 0)
            return;

        Vector3 spawnPos = firePoint != null ? firePoint.position : playerCamera.transform.position;
        GameObject projectile = Instantiate(grenadeProjectile, spawnPos, playerCamera.transform.rotation);

        Rigidbody rb = projectile.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.linearVelocity = playerCamera.transform.forward * projectileSpeed;
        }
    }

    void UpdateAmmoUI()
    {
        if (playerUI != null)
            playerUI.SetAmmo(ammoInventory.Get(ammoType));
    }
}
