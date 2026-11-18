using UnityEngine;
using System.Collections;

public class Shotgun : MonoBehaviour
{
    //gun stats
    public int magazineSize = 5;
    public float range = 50f;
    public float reloadTime = 2f;
    public float fireRate = 0.5f;

    //refs
    public GameObject grenadeProjectile;
    public float projectileSpeed = 30f;
    public Transform firePoint;
    public Camera playerCamera;

    //sound
    public AudioClip reloadSound;
    private AudioSource audioSource;

    private int currentAmmo;
    private bool isReloading = false;
    private float nextFireTime = 0f;
    private Coroutine reloadCoroutine;

    public PlayerUI playerUI;

    void Start()
    {
        currentAmmo = magazineSize;
        audioSource = GetComponent<AudioSource>();

        if (playerUI != null)
            playerUI.UpdateAmmo(currentAmmo);
    }

    void OnEnable()
    {
        if (playerUI != null)
            playerUI.UpdateAmmo(currentAmmo);
    }

    // Switching away kills the reload coroutine, so clear the reloading flag with it.
    void OnDisable()
    {
        CancelReload();
    }

    void Update()
    {
        if (PauseMenu.isMenuOpen) return;

        bool firePressed = Input.GetButtonDown("Fire1");
        if (firePressed && currentAmmo > 0 && Time.time >= nextFireTime)
        {
            CancelReload();
            Shoot();
        }

        if (Input.GetKeyDown(KeyCode.R) && currentAmmo < magazineSize && !isReloading)
        {
            reloadCoroutine = StartCoroutine(Reload());
        }

        if (!isReloading)
        {
            if (currentAmmo <= 0)
            {
                reloadCoroutine = StartCoroutine(Reload());
            }
            else if (PauseMenu.isAutoReloadEnabled && currentAmmo < magazineSize && !firePressed)
            {
                reloadCoroutine = StartCoroutine(Reload());
            }
        }

        if (Input.GetButtonDown("Fire2"))
        {
            ShootProjectile();
        }
    }

    void Shoot()
    {
        currentAmmo--;
        nextFireTime = Time.time + fireRate;

        if (playerUI != null)
            playerUI.UpdateAmmo(currentAmmo);

        Ray ray = playerCamera.ScreenPointToRay(new Vector3(Screen.width / 2, Screen.height / 2, 0));
        if (Physics.Raycast(ray, out RaycastHit hit, range))
        {
            if (hit.collider.CompareTag("Enemy"))
            {
                Enemy enemy = hit.collider.GetComponent<Enemy>();
                if (enemy != null)
                {
                    enemy.RegisterHit();
                }
            }
        }
    }

    void CancelReload()
    {
        if (reloadCoroutine != null)
        {
            StopCoroutine(reloadCoroutine);
            reloadCoroutine = null;
        }

        if (audioSource != null)
            audioSource.Stop();

        isReloading = false;
    }

    IEnumerator Reload()
    {
        isReloading = true;

        while (currentAmmo < magazineSize)
        {
            if (reloadSound != null && audioSource != null)
            {
                audioSource.clip = reloadSound;
                audioSource.Play();
            }

            yield return new WaitForSeconds(reloadTime);

            currentAmmo++;
            if (playerUI != null)
                playerUI.UpdateAmmo(currentAmmo);

            if (currentAmmo >= magazineSize) break;
        }

        isReloading = false;
        reloadCoroutine = null;
    }

    void ShootProjectile()
    {
        if (currentAmmo < 2)
            return;

        CancelReload();

        currentAmmo -= 2;
        if (playerUI != null)
            playerUI.UpdateAmmo(currentAmmo);

        Vector3 spawnPos = firePoint != null ? firePoint.position : playerCamera.transform.position;
        GameObject projectile = Instantiate(grenadeProjectile, spawnPos, playerCamera.transform.rotation);

        Rigidbody rb = projectile.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.linearVelocity = playerCamera.transform.forward * projectileSpeed;
        }
    }
}
