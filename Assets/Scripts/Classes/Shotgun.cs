using UnityEngine;

// No reloading: a shot that hits an enemy gives its bullet back, a miss loses it,
// and a kill gives one extra bullet.
public class Shotgun : MonoBehaviour
{
    //gun stats
    public int startingAmmo = 2;
    public float range = 50f;
    public float fireRate = 0.5f;

    //jump projectile
    public GameObject grenadeProjectile;
    public float projectileSpeed = 30f;
    public Transform firePoint;
    public Camera playerCamera;

    public PlayerUI playerUI;

    private int currentAmmo;
    private float nextFireTime = 0f;

    void Awake()
    {
        currentAmmo = startingAmmo;
    }

    void OnEnable()
    {
        UpdateAmmoUI();
    }

    void Update()
    {
        if (PauseMenu.isMenuOpen) return;

        if (Input.GetButtonDown("Fire1") && currentAmmo > 0 && Time.time >= nextFireTime)
            Shoot();

        if (Input.GetButtonDown("Fire2"))
            ShootProjectile();
    }

    void Shoot()
    {
        currentAmmo--;
        nextFireTime = Time.time + fireRate;

        Ray ray = playerCamera.ScreenPointToRay(new Vector3(Screen.width / 2, Screen.height / 2, 0));
        if (Physics.Raycast(ray, out RaycastHit hit, range) && hit.collider.CompareTag("Enemy"))
        {
            Enemy enemy = hit.collider.GetComponent<Enemy>();
            if (enemy != null)
            {
                currentAmmo++; // hit: bullet restored
                if (enemy.RegisterHit())
                    currentAmmo++; // kill: one extra bullet
            }
        }

        UpdateAmmoUI();
    }

    void ShootProjectile()
    {
        if (currentAmmo <= 0)
            return;

        currentAmmo--;
        UpdateAmmoUI();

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
            playerUI.UpdateAmmo(currentAmmo);
    }
}
