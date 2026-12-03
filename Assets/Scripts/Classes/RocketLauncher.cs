using UnityEngine;

public class RocketLauncher : MonoBehaviour
{
    //bullet
    public GameObject bullet;

    //gun stats
    public float fireRate, reloadTime;
    public int magazineSize;
    public float shootForce, upwardForce;

    //ammo: currentAmmo is what's in the magazine; reloads pull from the player's reserve
    public AmmoType ammoType = AmmoType.Rocket;
    private int currentAmmo;
    private AmmoInventory ammoInventory;

    //magazine size ui
    public PlayerUI playerUI;
    
    //bool vars
    private bool shooting, readyToShoot, reloading;

    //reference
    public Camera fpsCam;
    public Transform attackPoint;
    public ParticleSystem muzzleFlash;

    //bug fixing
    public bool allowInvoke = true;
    
    //sound
    public AudioClip shootSound;
    private AudioSource audioSource;
    public AudioClip reloadSound;

    private void Awake()
    {
        currentAmmo = magazineSize;
        readyToShoot = true;
        audioSource = GetComponent<AudioSource>();
        ammoInventory = GetComponentInParent<AmmoInventory>();
    }

    // Weapon switched away: drop pending reload/fire-rate timers so nothing is stuck when re-equipped.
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

        //shooting
        if (readyToShoot && shooting && currentAmmo > 0)
        {
            Shoot();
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
        if (muzzleFlash != null) muzzleFlash.Play();
        
        if (shootSound != null) audioSource.PlayOneShot(shootSound);
        
        readyToShoot = false;

        //raycast
        Ray ray = fpsCam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0));
        RaycastHit hit;
        Vector3 targetPoint;
        if (Physics.Raycast(ray, out hit))
            targetPoint = hit.point;
        else
            targetPoint = ray.GetPoint(75);

        //Calculate direction from attackPoint to targetPoint
        Vector3 directionWithoutSpread = targetPoint - attackPoint.position;

        //Instantiate bullet/projectile
        GameObject currentBullet = Instantiate(bullet, attackPoint.position, Quaternion.identity);
        //Rotate bullet to shoot direction
        currentBullet.transform.forward = directionWithoutSpread.normalized;

        //Add forces to bullet
        currentBullet.GetComponent<Rigidbody>().AddForce(directionWithoutSpread.normalized * shootForce, ForceMode.Impulse);
        currentBullet.GetComponent<Rigidbody>().AddForce(fpsCam.transform.up * upwardForce, ForceMode.Impulse);

        currentAmmo--;

        if (allowInvoke)
        {
            Invoke("ResetShot", fireRate);
            allowInvoke = false;
        }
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
        {
            Invoke("ReloadOneBullet", reloadTime);
        }
        else
        {
            reloading = false;
        }
    }
}


