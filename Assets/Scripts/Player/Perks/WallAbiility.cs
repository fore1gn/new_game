using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

public class WallAbility : Perk
{
    [Header("Wall")]
    [SerializeField] private GameObject wallPrefab;
    [SerializeField] private float wallSpawnDistance = 3f;
    [SerializeField] private float wallEmergeTime = 0.5f;
    [SerializeField] private float wallEmergeHeight = 7f;
    [SerializeField] private float wallCooldown = 5f;

    private float cooldownCounter;
    private GameObject activeWall;

    public bool CanPlace => cooldownCounter <= 0f;

    private void Update()
    {
        cooldownCounter -= Time.deltaTime;
    }

    public override void HandleInput(Transform playerTransform)
    {
        if (InputSystem.actions["UsePerk"].WasPressedThisFrame() && CanPlace)
            TrySpawnWall(playerTransform);
    }

    public override void ClearPerk()
    {
        if (activeWall != null)
        {
            Destroy(activeWall);
            activeWall = null;
        }
        cooldownCounter = 0f;
    }

    private void TrySpawnWall(Transform playerTransform)
    {
        if (activeWall != null)
            Destroy(activeWall);

        Vector3 spawnOrigin = playerTransform.position + playerTransform.forward * wallSpawnDistance + Vector3.up * 2f;
        if (Physics.Raycast(spawnOrigin, Vector3.down, out RaycastHit hit, 10f))
        {
            activeWall = Instantiate(wallPrefab, hit.point, playerTransform.rotation * Quaternion.Euler(0f, 90f, 0f));
            cooldownCounter = wallCooldown;
            StartCoroutine(EmergeWall(activeWall, hit.point));
        }
    }

    private IEnumerator EmergeWall(GameObject wall, Vector3 targetPos)
    {
        Vector3 hiddenPos = targetPos + Vector3.down * wallEmergeHeight;
        wall.transform.position = hiddenPos;

        float elapsed = 0f;
        while (elapsed < wallEmergeTime)
        {
            elapsed += Time.deltaTime;
            wall.transform.position = Vector3.Lerp(hiddenPos, targetPos, Mathf.SmoothStep(0f, 1f, elapsed / wallEmergeTime));
            yield return null;
        }

        wall.transform.position = targetPos;
    }
}