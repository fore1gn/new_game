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

    //drum: turns one step forward per round fired and one step back per round reloaded
    [Tooltip("Part of the model that turns with each shot and reload. Optional.")]
    public Transform drum;
    [Tooltip("Degrees the drum turns per round fired. Reloading a round turns it the same amount the other way.")]
    public float drumStep = -45f;
    [Tooltip("Axis the drum spins around, in the drum's own local space.")]
    public Vector3 drumAxis = Vector3.forward;
    [Tooltip("How fast the drum turns after a shot, in degrees per second. 0 snaps instantly.")]
    public float drumTurnSpeed = 600f;
    [Tooltip("Seconds the drum takes to turn for each reloaded round. The turn ends as the round goes in, so it starts this long before. Capped at the reload time.")]
    public float drumReloadTurnTime = 0.3f;
    private Quaternion drumRestRotation;
    private float drumAngle, drumTargetAngle;
    private bool drumReloadTurning;
    private float drumReloadTurnBegin, drumReloadTurnDuration;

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

        if (drum != null)
            drumRestRotation = drum.localRotation;
    }

    // Weapon switched away: drop pending reload/fire-rate timers so nothing is stuck when re-equipped.
    // activeSticky is kept, so it can still be detonated after switching back.
    private void OnDisable()
    {
        CancelInvoke();
        reloading = false;
        readyToShoot = true;
        allowInvoke = true;

        // Finish any turn in progress, so the drum isn't left between chambers. The reload was
        // cancelled, so a reload turn goes back to where it started.
        EndDrumReloadTurn(false);
        drumAngle = drumTargetAngle;
        ApplyDrumRotation();
    }

    private void Update()
    {
        // Purely visual, so it runs even while input is blocked. Paused time freezes it anyway.
        UpdateDrum();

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
                TurnDrum(1);
            }
        }
    }

    private void Shoot()
    {
        if (reloading)
        {
            reloading = false;
            CancelInvoke("ReloadOneBullet");
            EndDrumReloadTurn(false);
            audioSource.Stop();
        }
        readyToShoot = false;

        Launch(bullet, shootForce, upwardForce);

        currentAmmo--;
        TurnDrum(1);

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
        StartDrumReloadTurn();
    }

    private void ReloadOneBullet()
    {
        if (!reloading) return;

        if (ammoInventory.Take(ammoType, 1) == 0)
        {
            reloading = false;
            EndDrumReloadTurn(false);
            return;
        }

        if (reloadSound != null)
        {
            audioSource.clip = reloadSound;
            audioSource.Play();
        }

        currentAmmo++;
        EndDrumReloadTurn(true);

        if (CanReload())
        {
            Invoke("ReloadOneBullet", reloadTime);
            StartDrumReloadTurn();
        }
        else
            reloading = false;
    }

    // A shot turns the drum one step quickly (drumTurnSpeed).
    private void TurnDrum(int rounds)
    {
        drumTargetAngle += rounds * drumStep;
    }

    // Reloading a round turns the drum one step back over the last drumReloadTurnTime seconds
    // of the reload, finishing as the round goes in. It adds to any shot turn still in progress
    // instead of replacing it.
    private void StartDrumReloadTurn()
    {
        drumReloadTurning = true;
        drumReloadTurnDuration = Mathf.Clamp(drumReloadTurnTime, 0f, reloadTime);
        drumReloadTurnBegin = Time.time + reloadTime - drumReloadTurnDuration;
    }

    // Stops the reload turn where it is and hands that angle to the normal turn. If the round
    // went in, the drum's resting position moves back one step; if not, it turns back quickly.
    private void EndDrumReloadTurn(bool loaded)
    {
        if (!drumReloadTurning) return;

        drumAngle += DrumReloadOffset();
        drumReloadTurning = false;
        if (loaded)
            TurnDrum(-1);
    }

    private float DrumReloadOffset()
    {
        if (!drumReloadTurning) return 0f;

        // With no turn time, nothing happens until the round goes in, then the drum turns at drumTurnSpeed.
        if (drumReloadTurnDuration <= 0f) return 0f;

        float progress = Mathf.Clamp01((Time.time - drumReloadTurnBegin) / drumReloadTurnDuration);
        return -drumStep * progress;
    }

    private void UpdateDrum()
    {
        if (drum == null) return;

        drumAngle = drumTurnSpeed > 0f
            ? Mathf.MoveTowards(drumAngle, drumTargetAngle, drumTurnSpeed * Time.deltaTime)
            : drumTargetAngle;
        ApplyDrumRotation();
    }

    private void ApplyDrumRotation()
    {
        if (drum != null)
            drum.localRotation = drumRestRotation * Quaternion.AngleAxis(drumAngle + DrumReloadOffset(), drumAxis);
    }
}