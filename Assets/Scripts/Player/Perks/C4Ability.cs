using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using System.Collections;

public class C4Ability : Perk
{
    [Header("C4")]
    [SerializeField] private GameObject c4Prefab;
    [SerializeField] private float c4ThrowForce = 10f;
    [SerializeField] public float c4Cooldown = 5f;
    [SerializeField] private Slider c4Slider;

    private C4Explosive deployedC4;
    private bool c4Ready = true;
    private Player owningPlayer;

    private void Awake()
    {
        owningPlayer = GetComponentInParent<Player>();
    }

    public override void HandleInput(Transform playerTransform)
    {
        if (InputSystem.actions["UsePerk"].WasPressedThisFrame())
        {
            if (deployedC4 != null)
                DetonateC4();
            else if (c4Ready)
                ThrowC4();
        }
    }

    private void ThrowC4()
    {
        Ray ray = Camera.main.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0));
        Vector3 spawnPos = ray.origin + ray.direction * 2f;
        GameObject c4 = Instantiate(c4Prefab, spawnPos, Quaternion.identity);
        c4.GetComponent<Rigidbody>().AddForce(ray.direction * c4ThrowForce, ForceMode.Impulse);

        deployedC4 = c4.GetComponent<C4Explosive>();
        deployedC4?.SetOwner(owningPlayer);
    }

    private void DetonateC4()
    {
        if (deployedC4 == null || !deployedC4.stuck) return;
        deployedC4.Explode();
        deployedC4 = null;
        c4Ready = false;
        StartCoroutine(C4CooldownRoutine());
    }

    public override void ClearPerk()
    {
        if (deployedC4 != null)
        {
            Destroy(deployedC4.gameObject);
            deployedC4 = null;
        }
        StopAllCoroutines();
        c4Ready = true;
        if (c4Slider != null)
            c4Slider.gameObject.SetActive(false);
    }

    private IEnumerator C4CooldownRoutine()
    {
        float elapsed = 0f;

        if (c4Slider != null)
        {
            c4Slider.value = 0f;
            c4Slider.gameObject.SetActive(true);
        }

        while (elapsed < c4Cooldown)
        {
            elapsed += Time.deltaTime;
            if (c4Slider != null)
                c4Slider.value = elapsed / c4Cooldown;
            yield return null;
        }

        if (c4Slider != null)
        {
            c4Slider.value = 1f;
            c4Slider.gameObject.SetActive(false);
        }

        c4Ready = true;
    }
}