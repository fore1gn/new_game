using UnityEngine;
using System.Collections;

public class GrenadeLauncher : MonoBehaviour
{
    public GameObject bullet;

    //gun stats
    public float fireRate, reloadTime;
    public int magazineSize;
    public float shootForce, upwardForce;

    private int currentAmmo;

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
    }

    private void Update()
    {
        if (ClassMenu.IsMenuOpen) return;
        if (PauseMenu.isMenuOpen) return;
        if (Player._isRespawning) return;

        MyInput();

        if (playerUI != null)
            playerUI.SetAmmo(currentAmmo);
    }

    private void MyInput()
    {
        shooting = Input.GetKeyDown(KeyCode.Mouse0);

        if (Input.GetKeyDown(KeyCode.R) && currentAmmo < magazineSize && !reloading) Reload();

        bool autoReloadPartial = PauseMenu.isAutoReloadEnabled;
        if (!reloading)
        {
            if (currentAmmo <= 0)
                Reload();
            else if (autoReloadPartial && currentAmmo < magazineSize && !shooting)
                Reload();
        }

        if (readyToShoot && shooting && currentAmmo > 0)
            Shoot();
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

        Ray ray = fpsCam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0));
        RaycastHit hit;
        Vector3 targetPoint;
        if (Physics.Raycast(ray, out hit))
            targetPoint = hit.point;
        else
            targetPoint = ray.GetPoint(75);

        Vector3 direction = targetPoint - attackPoint.position;

        Rigidbody rb = Instantiate(bullet, attackPoint.position, Quaternion.identity).GetComponent<Rigidbody>();
        rb.transform.forward = direction.normalized;
        rb.AddForce(direction.normalized * shootForce, ForceMode.Impulse);
        rb.AddForce(fpsCam.transform.up * upwardForce, ForceMode.Impulse);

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

    private void ResetShot()
    {
        readyToShoot = true;
        allowInvoke = true;
    }

    private void Reload()
    {
        reloading = true;
        Invoke("ReloadOneBullet", reloadTime);
    }

    private void ReloadOneBullet()
    {
        if (!reloading) return;

        if (reloadSound != null)
        {
            audioSource.clip = reloadSound;
            audioSource.Play();
        }

        currentAmmo = Mathf.Min(currentAmmo + 1, magazineSize);

        if (currentAmmo < magazineSize)
            Invoke("ReloadOneBullet", reloadTime);
        else
            reloading = false;
    }
}