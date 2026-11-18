using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

public class Revolver : MonoBehaviour
{
    public float range;
    public float zoomFOV = 30f;
    public float zoomSpeed = 10f;

    public Camera viewmodelCamera;
    private float normalFOV = 90f;
    private float viewmodelNormalFOV;

    public float chargeTime = 0.5f;
    public float maxHoldTime = 5f;
    public int magazineSize = 10;
    public float reloadTime = 2f;

    private float holdTime = 0f;
    private bool isCharging = false;
    private int currentAmmo;
    private bool isReloading = false;

    public Player playerMovement;
    public float chargeGroundAccel = 10f;
    private float normalGroundAccel;

    public AudioSource audioSource;
    public AudioClip reloadClip;
    public AudioClip shootClip;

    public PlayerUI playerUI;

    private void Start()
    {
        currentAmmo = magazineSize;
        playerUI.UpdateAmmo(currentAmmo);
        normalFOV = 90f;
        if (viewmodelCamera != null)
            viewmodelNormalFOV = viewmodelCamera.fieldOfView;

        if (playerMovement != null)
            normalGroundAccel = playerMovement.groundAccel;
    }

    private void Update()
    {
        if (ClassMenu.IsMenuOpen) return;
        if (PauseMenu.isMenuOpen) return;

        if (Input.GetMouseButton(1))
        {
            Camera.main.fieldOfView = Mathf.Lerp(Camera.main.fieldOfView, zoomFOV, zoomSpeed * Time.deltaTime);
            if (viewmodelCamera != null)
                viewmodelCamera.fieldOfView = Mathf.Lerp(viewmodelCamera.fieldOfView, zoomFOV, zoomSpeed * Time.deltaTime);
        }
        else
        {
            Camera.main.fieldOfView = Mathf.Lerp(Camera.main.fieldOfView, normalFOV, zoomSpeed * Time.deltaTime);
            if (viewmodelCamera != null)
                viewmodelCamera.fieldOfView = Mathf.Lerp(viewmodelCamera.fieldOfView, viewmodelNormalFOV, zoomSpeed * Time.deltaTime);
        }

        if (isReloading) return;

        if (Input.GetMouseButtonDown(0))
        {
            isCharging = true;
            holdTime = 0f;
            if (playerMovement != null)
                playerMovement.groundAccel = chargeGroundAccel;
        }

        if (isCharging)
        {
            holdTime += Time.deltaTime;

            if (holdTime >= maxHoldTime)
            {
                Shoot();
                isCharging = false;
                holdTime = 0f;
                if (playerMovement != null)
                    playerMovement.groundAccel = normalGroundAccel;
            }
        }

        if (Input.GetMouseButtonUp(0))
        {
            if (isCharging && holdTime >= chargeTime)
                Shoot();

            isCharging = false;
            holdTime = 0f;
            if (playerMovement != null)
                playerMovement.groundAccel = normalGroundAccel;
        }

        if (Input.GetKeyDown(KeyCode.R) && currentAmmo < magazineSize)
            StartCoroutine(Reload());

        if (currentAmmo <= 0)
            StartCoroutine(Reload());
    }

    private IEnumerator Reload()
    {
        isReloading = true;
        playerUI.UpdateAmmo(currentAmmo);

        if (audioSource != null && reloadClip != null)
            audioSource.PlayOneShot(reloadClip);

        yield return new WaitForSeconds(reloadTime);

        currentAmmo = magazineSize;
        isReloading = false;
        playerUI.UpdateAmmo(currentAmmo);
    }

    public void Shoot()
    {
        if (currentAmmo <= 0) return;

        audioSource.clip = shootClip;
        audioSource.Play();

        currentAmmo--;
        playerUI.UpdateAmmo(currentAmmo);

        RaycastHit hit;
        if (Physics.Raycast(Camera.main.transform.position, Camera.main.transform.forward, out hit, range))
        {
            if (hit.collider.CompareTag("Enemy"))
            {
                Enemy enemy = hit.collider.GetComponent<Enemy>();
                if (enemy != null)
                    enemy.TakeDamage();
            }

            if (hit.collider.CompareTag("Wall"))
            {
                Wall wall = hit.collider.GetComponent<Wall>();
                if (wall != null)
                    wall.TakeHit();
            }
        }
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.red;
    }
}