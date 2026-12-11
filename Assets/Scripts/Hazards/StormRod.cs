using UnityEngine;

/// <summary>
/// Summit hazard 2: STORM ROD. Mechanic: lightning hits where you WERE.
/// While you are within range the rod picks the spot you are standing on and rings it. After a beat the bolt
/// comes down on that ring, not on you, so you must keep moving and be somewhere else when it lands.
/// </summary>
public sealed class StormRod : MonoBehaviour
{
    [SerializeField, Min(1f)] private float range = 9f;
    [SerializeField, Min(0f)] private float startDelay = 0f;
    [SerializeField, Min(0.5f)] private float restTime = 2.2f;
    [SerializeField, Min(0.3f)] private float markTime = 1.25f;
    [SerializeField, Min(0.1f)] private float boltTime = 0.2f;
    [SerializeField, Min(0.3f)] private float strikeRadius = 0.95f;
    [SerializeField, Min(1)] private int damage = 3;

    private enum Phase { Rest, Mark, Bolt }
    private Phase phase;
    private float timer;
    private Vector2 target;
    private bool struck;
    private Player player;
    private BattleManager battle;
    private SpriteRenderer marker, fill, bolt;

    private static readonly Color Violet = new Color32(170, 130, 235, 255);

    private void Start()
    {
        player = FindAnyObjectByType<Player>();
        battle = FindAnyObjectByType<BattleManager>();
        marker = HazardFx.Make(transform, "StormMark", HazardFx.Ring, Violet, -70);
        fill = HazardFx.Make(transform, "StormFill", HazardFx.Square, new Color(Violet.r, Violet.g, Violet.b, 0.2f), -71);
        bolt = HazardFx.Make(transform, "StormBolt", HazardFx.Square, new Color(0.95f, 0.9f, 1f, 1f), 250);
        // The marker objects live in world space, not under the (possibly scaled) rod.
        foreach (var sr in new[] { marker, fill, bolt }) sr.transform.SetParent(null, true);
        timer = -startDelay;
        Hide();
    }

    private void OnDestroy()
    {
        foreach (var sr in new[] { marker, fill, bolt }) if (sr != null) Destroy(sr.gameObject);
    }

    private void Hide()
    {
        marker.enabled = fill.enabled = bolt.enabled = false;
    }

    private void Update()
    {
        if (player == null) return;
        if (HazardFx.PlayerBusy(player, battle)) { phase = Phase.Rest; timer = 0f; Hide(); return; }
        float dt = Time.deltaTime;

        if (phase == Phase.Rest)
        {
            timer += dt;
            Hide();
            bool near = Vector2.Distance(player.transform.position, transform.position) <= range;
            if (timer >= restTime && near)
            {
                phase = Phase.Mark;
                timer = 0f;
                target = player.transform.position;      // where you are NOW, not where you will be
                struck = false;
            }
            return;
        }

        timer += dt;
        if (phase == Phase.Mark)
        {
            float t = Mathf.Clamp01(timer / markTime);
            marker.enabled = fill.enabled = true;
            bolt.enabled = false;
            marker.transform.position = new Vector3(target.x, target.y, 0f);
            fill.transform.position = marker.transform.position;
            marker.transform.localScale = Vector3.one * strikeRadius * 2f;
            fill.transform.localScale = Vector3.one * strikeRadius * 1.9f * Mathf.Lerp(0.1f, 1f, t);
            float blink = t > 0.7f ? (Mathf.Sin(t * 60f) > 0 ? 1f : 0.3f) : 1f;
            marker.color = new Color(Violet.r, Violet.g, Violet.b, blink);
            if (timer >= markTime) { phase = Phase.Bolt; timer = 0f; }
            return;
        }

        // Bolt: a tall flash on the marked spot.
        marker.enabled = false;
        fill.enabled = true;
        bolt.enabled = true;
        float height = 9f;
        bolt.transform.position = new Vector3(target.x, target.y + height * 0.5f, 0f);
        bolt.transform.localScale = new Vector3(strikeRadius * 0.45f * (1f - timer / boltTime * 0.5f), height, 1f);
        fill.transform.localScale = Vector3.one * strikeRadius * 2.2f;
        fill.color = new Color(1f, 0.95f, 1f, 0.6f);
        if (!struck)
        {
            struck = true;
            if (Vector2.Distance(player.transform.position, target) <= strikeRadius)
                HazardFx.Hurt(player, damage, Violet);
        }
        if (timer >= boltTime)
        {
            phase = Phase.Rest;
            timer = 0f;
            fill.color = new Color(Violet.r, Violet.g, Violet.b, 0.2f);
            Hide();
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Violet;
        Gizmos.DrawWireSphere(transform.position, range);
    }
}
