using UnityEngine;
using System.Collections;

// Strafing target dummy that respawns after dying. Not an AI enemy: it ignores the
// aggro/attack settings inherited from Enemy.
public class Enemy_test : Enemy {
    
    [SerializeField] private float strafeSpeed = 2f;
    [SerializeField] private float strafeDistance = 3f;
    private Vector3 startPosition;
    private float strafeTime;
    
    [SerializeField] private float respawnTime = 5f;
    [SerializeField] private int maxHits = 2;
    [SerializeField] private int maxHitsShotgun = 4;
    private int currentHits = 0;
    private int hitCount = 0;

    protected override int MaxHits => maxHits;

    public override void TakeDamage() {
        currentHits++;
        
        if (currentHits >= maxHits) {
            StartCoroutine(Respawn());
        }
    }
    
    // Shotgun hit. Returns true if this hit killed the enemy.
    public override bool RegisterHit() {
        hitCount++;

        if (hitCount >= maxHitsShotgun) {
            StartCoroutine(Respawn());
            return true;
        }
        return false;
    }

    public override void OnMeleeHit() {
        StartCoroutine(Respawn());
    }

    public override void InstantKill() {
        StartCoroutine(Respawn());
    }
    
    void Start() {
        startPosition = transform.position;
    }

    void Update() {
        strafeTime += Time.deltaTime * strafeSpeed;
        float offset = Mathf.Sin(strafeTime) * strafeDistance;
        transform.position = startPosition + transform.right * offset;
    }
    
    private IEnumerator Respawn() {
        GetComponent<Renderer>().enabled = false;
        GetComponent<Collider>().enabled = false;
        yield return new WaitForSeconds(respawnTime);
        currentHits = 0;
        hitCount = 0;
        transform.position = startPosition;
        strafeTime = 0;
        GetComponent<Renderer>().enabled = true;
        GetComponent<Collider>().enabled = true;
    }
}