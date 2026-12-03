using UnityEngine;
using System.Collections;

public class GrenadeLauncher : MonoBehaviour
{
    public GameObject bullet;
    public GameObject stickyBullet;
    private StickyProjectile activeSticky;
    private float nextStickyTime;

    //gun stats
    public float fireRate, reloadTime;
    public int magazineSize;
    public float shootForce, upwardForce;
    public float stickyShootForce;
    public float stickyCooldown = 1f; // after detonating, before the next sticky can be fired

    //ammo: currentAmmo is what's in the magazine (shared by both fire modes); reloads pull from the player's reserve
    public AmmoType ammoType = AmmoType.Grenade;
    private int currentAmmo;
    private AmmoInventory ammoInventory;

    //magazine size ui
    public PlayerUI playerUI;

    //bools
    private bool shooting, readyToShoot, reloading;

    //reference
    public Camera fpsCam;
    public Transform attackPoint;

    //bug fixing
    public bool allowInvoke = true;

    //sound
    public AudioClip[] shootSounds;
    private AudioSource audioSource;
    public AudioClip lastShotSound;
    public AudioClip reloadSound;

    private void Awake()
    {
        currentAmmo = magazineSize;
        readyToShoot = true;
        audioSource = GetComponent<AudioSource>();
        ammoInventory = GetComponentInParent<AmmoInventory>();
    }

    // Weapon switched away: drop pending reload/fire-rate timers so nothing is stuck when re-equipped.
    // activeSticky is kept, so it can still be detonated after switching back.
    private void OnDisable()
    {
        CancelInvoke();
        reloading = false;
        readyToShoot = true;
        allowInvoke = true;
    }

    private void Update()
    {
        if (GameState.InputBlocked) return;
        if (Player._isRespawning) return;

        MyInput();

        if (playerUI != null)
            playerUI.SetAmmo(currentAmmo, ammoInventory.Get(ammoType));
    }

    private void MyInput()
    {
        shooting = Input.GetKeyDown(KeyCode.Mouse0);

        //reloading: on R, when empty, or whenever not firing if auto reload is on
        if (!reloading && CanReload())
        {
            if (Input.GetKeyDown(KeyCode.R) || currentAmmo <= 0 || (PauseMenu.isAutoReloadEnabled && !shooting))
                Reload();
        }

        if (readyToShoot && shooting && currentAmmo > 0)
            Shoot();

        //sticky: first press fires, next press detonates
        if (Input.GetKeyDown(KeyCode.Mouse1))
        {
            if (activeSticky != null)
            {
                if (activeSticky.Detonate())
                    nextStickyTime = Time.time + stickyCooldown;
            }
            else if (Time.time >= nextStickyTime && currentAmmo > 0)
            {
                activeSticky = Launch(stickyBullet, stickyShootForce, 0f).GetComponent<StickyProjectile>();
                currentAmmo--;
            }
        }
    }

    private void Shoot()
    {
        if (reloading)
        {
            reloading = false;
            CancelInvoke("ReloadOneBullet");
            audioSource.Stop();
        }
        readyToShoot = false;

        Launch(bullet, shootForce, upwardForce);

        currentAmmo--;

        if (allowInvoke)
        {
            Invoke("ResetShot", fireRate);
            allowInvoke = false;
        }

        if (currentAmmo == 0 && lastShotSound != null)
            audioSource.PlayOneShot(lastShotSound, 2f);
        else if (shootSounds.Length > 0)
            audioSource.PlayOneShot(shootSounds[Random.Range(0, shootSounds.Length)], 2f);
    }

    private GameObject Launch(GameObject prefab, float force, float upForce)
    {
        Ray ray = fpsCam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0));
        RaycastHit hit;
        Vector3 targetPoint;
        if (Physics.Raycast(ray, out hit))
            targetPoint = hit.point;
        else
            targetPoint = ray.GetPoint(75);

        Vector3 direction = targetPoint - attackPoint.position;

        Rigidbody rb = Instantiate(prefab, attackPoint.position, Quaternion.identity).GetComponent<Rigidbody>();
        rb.transform.forward = direction.normalized;
        rb.AddForce(direction.normalized * force, ForceMode.Impulse);
        rb.AddForce(fpsCam.transform.up * upForce, ForceMode.Impulse);
        return rb.gameObject;
    }

    private void ResetShot()
    {
        readyToShoot = true;
        allowInvoke = true;
    }

    private bool CanReload()
    {
        return currentAmmo < magazineSize && ammoInventory.Get(ammoType) > 0;
    }

    private void Reload()
    {
        reloading = true;
        Invoke("ReloadOneBullet", reloadTime);
    }

    private void ReloadOneBullet()
    {
        if (!reloading) return;

        if (ammoInventory.Take(ammoType, 1) == 0)
        {
            reloading = false;
            return;
        }

        if (reloadSound != null)
        {
            audioSource.clip = reloadSound;
            audioSource.Play();
        }

        currentAmmo++;

        if (CanReload())
            Invoke("ReloadOneBullet", reloadTime);
        else
            reloading = false;
    }
}