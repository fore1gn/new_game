using UnityEngine;
using UnityEngine.UI;

public class Mano_Character : MonoBehaviour
{
    [Header("Projectile")]
    [SerializeField] private GameObject TP_projectile;
    [SerializeField] private Transform FirePoint;
    [SerializeField] private float projectileForce = 20f;
    [SerializeField] private float projectileCooldown = 1f;
    private float nextProjectileTime = 0f;
    private bool hasActiveProjectile = false;

    [Header("Melee")]
    [SerializeField] private float meleeRange = 2f;
    [SerializeField] private float meleeCooldown = 0.5f;
    private float nextMeleeTime = 0f;

    [Header("FOV Effect")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private float fovBoost = 10f;
    [SerializeField] private float fovDuration = 0.3f;
    private float defaultFOV;
    private Coroutine fovCoroutine;

    public Slider TProjectileSlider;

    void Start()
    {
        if (TProjectileSlider != null)
            TProjectileSlider.maxValue = 1f;

        if (playerCamera == null)
            playerCamera = Camera.main;

        defaultFOV = playerCamera.fieldOfView;
    }

    void OnEnable()
    {
        if (TProjectileSlider != null)
            TProjectileSlider.gameObject.SetActive(true);
    }

    void OnDisable()
    {
        if (TProjectileSlider != null)
            TProjectileSlider.gameObject.SetActive(false);

        // Switching away mid FOV effect stops the coroutine, so restore the FOV.
        if (fovCoroutine != null)
        {
            playerCamera.fieldOfView = defaultFOV;
            fovCoroutine = null;
        }
    }

    void Update()
    {
        if (GameState.InputBlocked) return;

        if (Input.GetMouseButtonDown(1) && Time.time >= nextProjectileTime && !hasActiveProjectile)
        {
            ShootProjectile();
        }

        if (Input.GetMouseButtonDown(0) && Time.time >= nextMeleeTime)
        {
            MeleeAttack();
        }

        //update cooldown slider every frame
        if (TProjectileSlider != null)
            TProjectileSlider.value = GetProjectileCooldownProgress();
    }

    void ShootProjectile()
    {
        GameObject projectile = Instantiate(TP_projectile, FirePoint.position, FirePoint.rotation);
        Rigidbody rb = projectile.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.AddForce(FirePoint.forward * projectileForce, ForceMode.Impulse);
        }

        TProjectile proj = projectile.GetComponent<TProjectile>();
        if (proj != null)
        {
            proj.player = GetComponentInParent<Player>().transform; // teleport the player, not the weapon object
            proj.OnProjectileCollision += OnProjectileHit;
        }

        nextProjectileTime = Time.time + projectileCooldown;
        hasActiveProjectile = true;
    }

    private void OnProjectileHit()
    {
        hasActiveProjectile = false;

        // Projectile can land after switching weapons; coroutines can't start on an inactive object.
        if (!isActiveAndEnabled) return;

        if (fovCoroutine != null)
            StopCoroutine(fovCoroutine);
        fovCoroutine = StartCoroutine(FOVEffect());
    }

    void MeleeAttack()
    {
        Vector3 sphereCenter = FirePoint.position + FirePoint.forward * (meleeRange * 0.5f);
        Collider[] hits = Physics.OverlapSphere(sphereCenter, meleeRange * 0.5f);

        foreach (Collider hit in hits)
        {
            if (hit.CompareTag("Enemy"))
            {
                Enemy enemy = hit.GetComponent<Enemy>();
                if (enemy != null)
                {
                    enemy.OnMeleeHit();
                    break; //only hit one enemy per attack
                }
            }
        }

        nextMeleeTime = Time.time + meleeCooldown;
    }

    private float GetProjectileCooldownProgress()
    {
        if (Time.time >= nextProjectileTime)
            return 1f;

        float elapsed = Time.time - (nextProjectileTime - projectileCooldown);
        return elapsed / projectileCooldown;
    }

    private System.Collections.IEnumerator FOVEffect()
    {
        playerCamera.fieldOfView = defaultFOV - fovBoost;

        float elapsed = 0f;

        while (elapsed < fovDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / fovDuration;
            playerCamera.fieldOfView = Mathf.Lerp(defaultFOV - fovBoost, defaultFOV, t);
            yield return null;
        }

        playerCamera.fieldOfView = defaultFOV;
    }
}