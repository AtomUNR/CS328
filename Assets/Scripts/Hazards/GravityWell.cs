using UnityEngine;

/// <summary>
/// Summit hazard 3: GRAVITY WELL. Mechanic: it PULLS you in.
/// Inside its field the player is dragged toward the middle, harder the closer they get (you can still walk away,
/// but not by drifting). Touching the dark core hurts once a second.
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
    private float damageTimer;
    private SpriteRenderer body, field;

    private static readonly Color Violet = new Color32(150, 110, 210, 255);

    private void Start()
    {
        player = FindAnyObjectByType<Player>();
        battle = FindAnyObjectByType<BattleManager>();
        body = GetComponentInChildren<SpriteRenderer>();
        field = HazardFx.Make(transform, "WellField", HazardFx.ThinRing, new Color(Violet.r, Violet.g, Violet.b, 0.55f), (body != null ? body.sortingOrder : 0) - 1);
        field.transform.localScale = Vector3.one * fieldRadius * 2f / Mathf.Max(0.0001f, transform.lossyScale.x);
    }

    private void Update()
    {
        // Spin the picture, breathe the field ring.
        if (body != null) body.transform.Rotate(0f, 0f, -70f * Time.deltaTime);
        float breathe = 1f + 0.04f * Mathf.Sin(Time.time * 3f);
        field.transform.localScale = Vector3.one * fieldRadius * 2f * breathe / Mathf.Max(0.0001f, transform.lossyScale.x);

        if (player == null || HazardFx.PlayerBusy(player, battle)) return;
        Vector2 toCentre = (Vector2)transform.position - (Vector2)player.transform.position;
        float distance = toCentre.magnitude;
        if (distance > fieldRadius || distance < 0.0001f) { damageTimer = 0f; return; }

        float closeness = 1f - distance / fieldRadius;
        float speed = Mathf.Lerp(pullSpeed, maxPullSpeed, closeness);
        HazardFx.Nudge(player, toCentre / distance * Mathf.Min(speed * Time.deltaTime, distance));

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
