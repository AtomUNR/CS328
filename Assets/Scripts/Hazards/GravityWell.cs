using System.Collections;
using UnityEngine;

/// <summary>
/// Summit hazard 3: GRAVITY WELL. Mechanic: it PULLS you in, and the middle is a hole in the tower.
/// Inside its field the player is dragged toward the middle, harder the closer they get (you can still walk away,
/// but not by drifting). Reach the dark core and you fall down the tower, then land back in front of the arrival portal.
/// </summary>
public sealed class GravityWell : MonoBehaviour
{
    [SerializeField, Min(0.5f)] private float fieldRadius = 3.4f;
    [SerializeField, Min(0.1f)] private float coreRadius = 0.7f;
    [Tooltip("Pull speed at the edge of the field; it grows toward the middle.")]
    [SerializeField, Min(0f)] private float pullSpeed = 2.6f;
    [SerializeField, Min(0f)] private float maxPullSpeed = 5.2f;
    [Tooltip("Damage taken from the fall.")]
    [SerializeField, Min(0)] private int fallDamage = 1;
    [SerializeField, Min(0.2f)] private float fallTime = 0.8f;

    private Player player;
    private BattleManager battle;
    private SpriteRenderer body;
    private bool falling;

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

        if (falling || player == null || HazardFx.PlayerBusy(player, battle)) return;
        Vector2 toCentre = (Vector2)transform.position - (Vector2)player.transform.position;
        float distance = toCentre.magnitude;
        if (distance > fieldRadius) return;

        if (distance <= coreRadius)
        {
            StartCoroutine(Fall());
            return;
        }

        float closeness = 1f - distance / fieldRadius;
        float speed = Mathf.Lerp(pullSpeed, maxPullSpeed, closeness);
        HazardFx.Nudge(player, toCentre / distance * Mathf.Min(speed * Time.deltaTime, distance));
    }

    private IEnumerator Fall()
    {
        falling = true;
        HazardFx.SetControl(player, false);
        Transform t = player.transform;
        Vector3 startScale = t.localScale;
        Vector3 startPosition = t.position;
        Vector3 hole = transform.position;

        // Spiral into the hole: shrink, spin and slide to the middle.
        for (float time = 0f; time < fallTime; time += Time.deltaTime)
        {
            float k = time / fallTime;
            t.position = Vector3.Lerp(startPosition, hole, k);
            t.localScale = startScale * (1f - k);
            t.rotation = Quaternion.Euler(0f, 0f, 540f * k);
            yield return null;
        }

        // Land in front of the arrival portal.
        Portal portal = FindAnyObjectByType<Portal>();
        Vector3 landing = portal != null ? portal.transform.position + Vector3.down * 1.1f : new Vector3(0f, -1.8f, 0f);
        Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
        if (rb != null) rb.position = landing;
        t.position = landing;
        t.rotation = Quaternion.identity;
        t.localScale = startScale;
        HazardFx.SetControl(player, true);
        HazardFx.Hurt(player, fallDamage, Violet);
        falling = false;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Violet;
        Gizmos.DrawWireSphere(transform.position, fieldRadius);
        Gizmos.DrawWireSphere(transform.position, coreRadius);
    }
}
