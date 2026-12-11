using UnityEngine;

/// <summary>
/// Summit hazard 1: GUST VENT. Mechanic: it SHOVES you.
/// The vent rests, then its arrows pulse (warning), then it blows a gust along its length: anyone standing in the
/// lane is pushed hard the way the arrows point (rotate the object to aim it, the arrows point along its right
/// side). It does little damage itself; the danger is being carried into something else.
/// The pad itself is a hole: step ON it (instead of walking around it) and you fall down the tower into the wizard's room.
/// </summary>
public sealed class GustVent : MonoBehaviour
{
    [Header("Cycle (seconds)")]
    [SerializeField, Min(0f)] private float startDelay = 0f;
    [SerializeField, Min(0.1f)] private float restTime = 2.2f;
    [SerializeField, Min(0.1f)] private float warningTime = 0.9f;
    [SerializeField, Min(0.1f)] private float blowTime = 1.4f;

    [Header("Gust")]
    [SerializeField, Min(0.5f)] private float laneLength = 5.5f;
    [SerializeField, Min(0.5f)] private float laneWidth = 2.2f;
    [SerializeField, Min(0f)] private float pushSpeed = 6.5f;
    [Tooltip("Damage when the gust first catches you. 0 = a pure shove.")]
    [SerializeField, Min(0)] private int damage = 1;

    private enum Phase { Rest, Warning, Blow }
    private Phase phase;
    private float timer;
    private bool caught, falling;
    private Player player;
    private BattleManager battle;
    private SpriteRenderer plate, lane;
    private SpriteRenderer[] streaks;
    private float[] streakProgress;

    private static readonly Color Teal = new Color32(70, 190, 178, 255);

    private void Start()
    {
        player = FindAnyObjectByType<Player>();
        battle = FindAnyObjectByType<BattleManager>();
        plate = GetComponentInChildren<SpriteRenderer>();
        lane = HazardFx.Make(transform, "GustLane", HazardFx.Square, new Color(Teal.r, Teal.g, Teal.b, 0f), (plate != null ? plate.sortingOrder : 0) - 1);
        lane.transform.localPosition = new Vector3(laneLength * 0.5f + 0.4f, 0f, 0f);
        lane.transform.localScale = new Vector3(laneLength, laneWidth, 1f);
        streaks = new SpriteRenderer[10];
        streakProgress = new float[streaks.Length];
        for (int i = 0; i < streaks.Length; i++)
        {
            streaks[i] = HazardFx.Make(transform, "Streak", HazardFx.Square, new Color(0.8f, 1f, 0.95f, 0f), (plate != null ? plate.sortingOrder : 0) + 1);
            streakProgress[i] = Random.value;
        }
        timer = -startDelay;
    }

    private void Update()
    {
        if (player == null) return;
        if (falling) return;
        bool busy = HazardFx.PlayerBusy(player, battle);
        if (!busy && plate != null && OnPad())
        {
            falling = true;
            StartCoroutine(HazardFx.FallToWizardRoom(player, plate.bounds.center));
            return;
        }
        if (!busy) Advance(Time.deltaTime);
        Visuals(Time.deltaTime);
        if (busy || phase != Phase.Blow) return;

        Vector3 local = transform.InverseTransformPoint(player.transform.position);
        bool inLane = local.x > 0f && local.x < laneLength + 0.4f && Mathf.Abs(local.y) < laneWidth * 0.5f;
        if (!inLane) return;
        if (!caught)
        {
            caught = true;
            HazardFx.Hurt(player, damage, Teal);
        }
        HazardFx.Nudge(player, (Vector2)transform.right * pushSpeed * Time.deltaTime);
    }

    private bool OnPad()
    {
        Bounds pad = plate.bounds;
        Vector3 p = player.transform.position;
        return Mathf.Abs(p.x - pad.center.x) < pad.extents.x * 0.85f && Mathf.Abs(p.y - pad.center.y) < pad.extents.y * 0.85f;
    }

    private void Advance(float dt)
    {
        timer += dt;
        float length = phase == Phase.Rest ? restTime : phase == Phase.Warning ? warningTime : blowTime;
        if (timer < length) return;
        timer = 0f;
        phase = (Phase)(((int)phase + 1) % 3);
        caught = false;
    }

    private void Visuals(float dt)
    {
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 18f);
        if (plate != null)
            plate.color = phase == Phase.Warning ? Color.Lerp(Color.white, new Color(0.6f, 1f, 0.95f), pulse) : Color.white;
        lane.color = new Color(Teal.r, Teal.g, Teal.b, phase == Phase.Blow ? 0.22f : phase == Phase.Warning ? 0.06f + 0.06f * pulse : 0f);
        for (int i = 0; i < streaks.Length; i++)
        {
            bool on = phase == Phase.Blow;
            streakProgress[i] = (streakProgress[i] + dt * (1.6f + (i % 3) * 0.5f)) % 1f;
            float x = 0.4f + streakProgress[i] * laneLength;
            float y = (((i * 37) % 10) / 10f - 0.45f) * laneWidth * 0.9f;
            streaks[i].transform.localPosition = new Vector3(x, y, 0f);
            streaks[i].transform.localScale = new Vector3(0.55f, 0.07f, 1f);
            streaks[i].color = new Color(0.85f, 1f, 0.95f, on ? 0.9f * Mathf.Sin(streakProgress[i] * Mathf.PI) : 0f);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = Teal;
        Gizmos.DrawWireCube(new Vector3(laneLength * 0.5f + 0.4f, 0f, 0f), new Vector3(laneLength, laneWidth, 0f));
    }
}
