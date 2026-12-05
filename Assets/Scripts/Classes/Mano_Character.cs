using System.Collections.Generic;
using UnityEngine;

public class Mano_Character : MonoBehaviour
{
    [Header("Melee")]
    [SerializeField] private float meleeCooldown = 0.5f;
    [Tooltip("Animator on the arms model. Without one, the whole swing hits at once on click.")]
    [SerializeField] private Animator armsAnimator;
    [Tooltip("Name of the attack state in the arms' Animator Controller.")]
    [SerializeField] private string attackState = "Attack";
    [Tooltip("Point in the attack animation (0 = start, 1 = end) from which the player can switch weapons again. Keep it at or after Hit End, or switching away cuts the hit short.")]
    [SerializeField, Range(0f, 1f)] private float switchAllowedAt = 0.8f;

    // The swing is an arc swept from the camera, not the sword mesh: the viewmodel is drawn
    // close to the camera, so its world position doesn't match where it appears to hit.
    [Header("Melee Swing")]
    [Tooltip("Camera the swing is swept from. Defaults to the main camera.")]
    [SerializeField] private Camera playerCamera;
    [Tooltip("How far from the camera the blade reaches. Enemies attack from 2.5 m.")]
    [SerializeField] private float meleeReach = 2.5f;
    [Tooltip("Thickness of the swept blade. Bigger is more forgiving to aim.")]
    [SerializeField] private float bladeRadius = 0.3f;
    [Tooltip("Point in the attack animation (0 = start, 1 = end) where the blade starts sweeping.")]
    [SerializeField, Range(0f, 1f)] private float hitStart = 0.36f;
    [Tooltip("Point in the attack animation (0 = start, 1 = end) where the blade stops sweeping.")]
    [SerializeField, Range(0f, 1f)] private float hitEnd = 0.58f;
    [Tooltip("Where the sweep starts, in degrees from the crosshair (x = right, y = up).")]
    [SerializeField] private Vector2 swingFrom = new Vector2(45f, 15f);
    [Tooltip("Where the sweep ends, in degrees from the crosshair (x = right, y = up).")]
    [SerializeField] private Vector2 swingTo = new Vector2(-45f, -15f);

    private const float SweepStepDegrees = 5f;
    private float nextMeleeTime = 0f;
    private int attackHash;
    private int bladeMask;
    private bool swinging;
    private bool attacking; // from the click until the attack animation reaches switchAllowedAt
    private float swept; // how much of the arc (0..1) the current swing has covered

    // True from the click until the attack animation reaches switchAllowedAt.
    // WeaponSwitcher doesn't switch weapons while it's true.
    public bool IsAttacking => attacking;
    private readonly HashSet<Enemy> hitThisSwing = new HashSet<Enemy>();

    void Start()
    {
        if (playerCamera == null)
            playerCamera = Camera.main;

        attackHash = Animator.StringToHash(attackState);
        bladeMask = Physics.DefaultRaycastLayers & ~LayerMask.GetMask("Player");
    }

    void OnDisable()
    {
        swinging = false;
        attacking = false;
    }

    void Update()
    {
        // Not input, so a swing plays out while the inventory or a conversation is open, like
        // the enemies do. While paused the Animator is frozen, so the swing doesn't advance.
        UpdateSwing();
        UpdateAttacking();

        if (GameState.InputBlocked) return;

        if (Input.GetMouseButtonDown(0) && Time.time >= nextMeleeTime)
        {
            StartMeleeAttack();
        }
    }

    void StartMeleeAttack()
    {
        nextMeleeTime = Time.time + meleeCooldown;
        hitThisSwing.Clear();
        swept = 0f;

        if (armsAnimator == null)
        {
            SweepArc(0f, 1f); // no animation to follow, so the whole swing lands at once
            return;
        }

        // Restart the swing from its first frame, even if the last one hasn't finished.
        armsAnimator.Play(attackHash, 0, 0f);
        swinging = true;
        attacking = true;
    }

    // The attack state has no transition out, so the Animator stays in it after it has played.
    // Switching is allowed again once the state's normalized time reaches switchAllowedAt,
    // or if another state took over.
    void UpdateAttacking()
    {
        if (!attacking) return;

        AnimatorStateInfo state = armsAnimator.GetCurrentAnimatorStateInfo(0);
        if (state.shortNameHash != attackHash || state.normalizedTime >= switchAllowedAt)
            attacking = false;
    }

    // The blade follows the animation: as the attack state plays through hitStart..hitEnd,
    // the sweep advances along the arc by the same amount, so the hit lands when the sword
    // visibly crosses the enemy. Using the state's progress keeps this in sync if its Speed changes.
    void UpdateSwing()
    {
        if (!swinging) return;

        // Play() takes effect in the Animator's update, which runs after Update, so the first
        // check happens a frame after the click, when the attack state is already current.
        AnimatorStateInfo state = armsAnimator.GetCurrentAnimatorStateInfo(0);
        if (state.shortNameHash != attackHash)
        {
            swinging = false; // the attack was interrupted
            return;
        }

        float progress = Mathf.InverseLerp(hitStart, hitEnd, state.normalizedTime);
        if (progress > swept)
        {
            SweepArc(swept, progress);
            swept = progress;
        }

        if (progress >= 1f)
            swinging = false;
    }

    // Casts along the arc from one point to another, finely enough that nothing slips through
    // between frames. Each cast stops at the first thing it meets, so walls block the blade.
    // An enemy is hit at most once per swing, but one swing can hit several enemies.
    void SweepArc(float from, float to)
    {
        Transform cam = playerCamera.transform;
        float angle = Vector3.Angle(ArcDirection(from), ArcDirection(to));
        int steps = Mathf.Max(1, Mathf.CeilToInt(angle / SweepStepDegrees));

        for (int i = from <= 0f ? 0 : 1; i <= steps; i++)
        {
            Vector3 direction = cam.rotation * ArcDirection(Mathf.Lerp(from, to, (float)i / steps));
            bool blocked = Physics.SphereCast(cam.position, bladeRadius, direction, out RaycastHit hit,
                meleeReach, bladeMask, QueryTriggerInteraction.Ignore);
            bool hitEnemy = blocked && hit.collider.CompareTag("Enemy");

            // Visible in the Scene view (or the Game view with Gizmos on): red where it hit an enemy.
            Debug.DrawRay(cam.position, direction * (blocked ? hit.distance : meleeReach), hitEnemy ? Color.red : Color.yellow, 1f);

            if (hitEnemy && hit.collider.TryGetComponent(out Enemy enemy) && hitThisSwing.Add(enemy))
                enemy.OnMeleeHit();
        }
    }

    // Direction of a point along the arc (0 = swingFrom, 1 = swingTo), relative to the camera.
    Vector3 ArcDirection(float t)
    {
        Vector2 angles = Vector2.Lerp(swingFrom, swingTo, t);
        return Quaternion.Euler(-angles.y, angles.x, 0f) * Vector3.forward;
    }

    // Draws the swing's arc in the Scene view while this object is selected.
    void OnDrawGizmosSelected()
    {
        if (playerCamera == null) return;

        Transform cam = playerCamera.transform;
        Gizmos.color = Color.yellow;
        Vector3 previous = cam.position;
        for (int i = 0; i <= 12; i++)
        {
            Vector3 point = cam.position + cam.rotation * ArcDirection(i / 12f) * meleeReach;
            Gizmos.DrawLine(previous, point);
            previous = point;
        }
        Gizmos.DrawLine(previous, cam.position);
    }
}