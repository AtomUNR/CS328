using UnityEngine;

/// <summary>
/// Summit hazard 3: GRAVITY WELL. Mechanic: it PULLS you in.
/// Inside its field the player is dragged toward the middle, harder the closer they get (you can still walk away,
/// but not by drifting). Touching the dark core hurts once a second. The pull range is not drawn.
/// </summary>
public sealed class GravityWell : MonoBehaviour
{
    [SerializeField, Min(0.5f)] private float fieldRadius = 3.4f;
    [SerializeField, Min(0.1f)] private float coreRadius = 0.7f;
    [Tooltip("Pull speed at the edge of the field; it grows toward the middle.")]
    [SerializeField, Min(0f)] private float pullSpeed = 2.6f;
    [SerializeField, Min(0f)] private float maxPullSpeed = 5.2f;
    [SerializeField, Min(1)] private int damage = 2;
    [SerializeField, Min(0.2f)] private float damageEvery = 1f;

    private Player player;
    private BattleManager battle;
    private SpriteRenderer body;
    private float damageTimer;

    private static readonly Color Violet = new Color32(150, 110, 210, 255);

    private void Start()
    {
        player = FindAnyObjectByType<Player>();
        battle = FindAnyObjectByType<BattleManager>();
        body = GetComponentInChildren<SpriteRenderer>();
    }

    private void Update()
    {
        // Spin the picture; it is the only marker, the pull range is not drawn.
        if (body != null) body.transform.Rotate(0f, 0f, -70f * Time.deltaTime);

        if (player == null || HazardFx.PlayerBusy(player, battle)) return;
        Vector2 toCentre = (Vector2)transform.position - (Vector2)player.transform.position;
        float distance = toCentre.magnitude;
        if (distance > fieldRadius) { damageTimer = 0f; return; }

        float closeness = 1f - distance / fieldRadius;
        float speed = Mathf.Lerp(pullSpeed, maxPullSpeed, closeness);
        HazardFx.Nudge(player, toCentre / Mathf.Max(0.0001f, distance) * Mathf.Min(speed * Time.deltaTime, distance));

        if (distance > coreRadius) { damageTimer = 0f; return; }
        damageTimer -= Time.deltaTime;
        if (damageTimer <= 0f)
        {
            damageTimer = damageEvery;
            HazardFx.Hurt(player, damage, Violet);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Violet;
        Gizmos.DrawWireSphere(transform.position, fieldRadius);
        Gizmos.DrawWireSphere(transform.position, coreRadius);
    }
}
