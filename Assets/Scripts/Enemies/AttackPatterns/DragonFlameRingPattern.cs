using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Dragon attack 2: RING OF FLAME.
///
/// A ring of fireballs appears around the edge of the arena and closes in on the middle. Every ring has ONE open
/// gap, and the gap keeps turning as the ring shrinks. You have to be standing in the gap at the moment the ring
/// sweeps over you. The next ring opens its gap on the other side of the arena from where you are standing, so you
/// can never just stay put.
/// </summary>
public sealed class DragonFlameRingPattern : EnemyAttackPattern
{
    [Header("Rings")]
    [SerializeField, Min(0.5f)] private float ringInterval = 2.1f;
    [SerializeField, Min(1f)] private float closeInTime = 3.4f;
    [Tooltip("How long a new ring glows faintly (harmless) before it turns solid.")]
    [SerializeField, Min(0f)] private float fadeInTime = 0.7f;
    [SerializeField, Range(10, 40)] private int fireballsPerRing = 26;
    [SerializeField, Min(2f)] private float fireballRadius = 11f;

    [Header("The gap")]
    [SerializeField, Range(30f, 120f)] private float gapDegrees = 78f;
    [SerializeField] private float gapTurnDegreesPerSecond = 32f;
    [Tooltip("Whatever the ring's size, the gap is never narrower than this many arena units.")]
    [SerializeField, Min(20f)] private float minimumGapWidth = 64f;

    [Header("Finale")]
    [Tooltip("In the last seconds every ring is chased by a second one whose gap is round the other side.")]
    [SerializeField, Min(1f)] private float finaleStart = 14f;
    [SerializeField, Min(0.3f)] private float chaseDelay = 1.15f;
    [SerializeField, Range(40f, 140f)] private float chaseGapOffset = 85f;

    [Header("Sounds")]
    [SerializeField] private AudioClip ringSound;
    [SerializeField] private AudioClip hitSound;
    [SerializeField, Range(0f, 1f)] private float soundVolume = 0.7f;

    private sealed class Ring
    {
        public float Age;
        public float StartRadius;       // fixed when the ring spawns, so a resizing arena can't make it jump
        public float GapCentre;          // degrees
        public float TurnDirection;
        public Image[] Balls;
        public float[] Angles;           // degrees, one per ball
    }

    private readonly List<Ring> rings = new List<Ring>();
    private DodgePhaseController owner;
    private RectTransform arena;
    private float ringTimer, elapsed, chaseTimer = -1f, chaseGap;

    public override void Initialize(DodgePhaseController controller, RectTransform arenaArea)
    {
        owner = controller;
        arena = arenaArea;
        ringTimer = 0f;
        elapsed = 0f;
        chaseTimer = -1f;
        ClearProjectiles();
    }

    private void OnDisable()
    {
        StopSfx();
    }

    public override void Tick(float deltaTime, Vector2 essenceBefore, Vector2 essenceAfter, float essenceRadius)
    {
        if (owner == null || arena == null || deltaTime <= 0f) return;
        elapsed += deltaTime;
        bool finale = elapsed >= finaleStart;
        ringTimer -= deltaTime;
        if (ringTimer <= 0f)
        {
            float gap = SpawnRing(essenceAfter, float.NaN);
            ringTimer += ringInterval * (finale ? 1.25f : 1f);
            if (finale) { chaseTimer = chaseDelay; chaseGap = gap + (Random.value < 0.5f ? -1f : 1f) * chaseGapOffset; }
        }
        if (chaseTimer > 0f)
        {
            chaseTimer -= deltaTime;
            if (chaseTimer <= 0f) SpawnRing(essenceAfter, chaseGap);
        }

        float hit = fireballRadius + essenceRadius;
        for (int r = rings.Count - 1; r >= 0; r--)
        {
            Ring ring = rings[r];
            ring.Age += deltaTime;
            ring.GapCentre += ring.TurnDirection * gapTurnDegreesPerSecond * deltaTime;

            float t = ring.Age / closeInTime;
            float radius = Mathf.Lerp(ring.StartRadius, 0f, t);
            float alpha = fadeInTime <= 0f ? 1f : Mathf.Clamp01(ring.Age / fadeInTime);
            bool solid = alpha >= 1f;
            // Small rings would have a gap too narrow to fit through, so the gap widens as the ring closes in.
            float halfGap = Mathf.Min(150f, Mathf.Max(gapDegrees, Mathf.Rad2Deg * minimumGapWidth / Mathf.Max(radius, 1f))) * 0.5f;

            for (int i = 0; i < ring.Balls.Length; i++)
            {
                float angle = ring.Angles[i] + ring.GapCentre;
                bool inGap = Mathf.Abs(Mathf.DeltaAngle(angle, ring.GapCentre)) < halfGap;
                Image ball = ring.Balls[i];
                ball.enabled = !inGap;
                if (inGap) continue;

                float rad = angle * Mathf.Deg2Rad;
                Vector2 position = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * radius;
                ball.rectTransform.anchoredPosition = position;
                ball.color = new Color(1f, 1f, 1f, solid ? 1f : 0.3f * alpha);

                if (solid && (position - essenceAfter).sqrMagnitude <= hit * hit && owner.TryTakeHit())
                    PlaySfx(hitSound, soundVolume);
            }

            if (t >= 1f) Remove(r);
        }
    }

    // Returns the angle its gap opened at. `forcedGap` (not NaN) is used by the chasing ring in the finale.
    private float SpawnRing(Vector2 player, float forcedGap)
    {
        PlaySfx(ringSound, soundVolume);
        // Open the gap a good way round the arena from the player (never where they already stand), to one side.
        float playerAngle = Mathf.Atan2(player.y, player.x) * Mathf.Rad2Deg;
        float gap = float.IsNaN(forcedGap) ? playerAngle + (Random.value < 0.5f ? -1f : 1f) * Random.Range(70f, 125f) : forcedGap;
        var ring = new Ring
        {
            StartRadius = new Vector2(arena.rect.width, arena.rect.height).magnitude * 0.5f + fireballRadius,
            GapCentre = gap,
            TurnDirection = Random.value < 0.5f ? -1f : 1f,
            Balls = new Image[fireballsPerRing],
            Angles = new float[fireballsPerRing]
        };
        for (int i = 0; i < fireballsPerRing; i++)
        {
            ring.Angles[i] = i * 360f / fireballsPerRing;      // measured from the gap's own centre, see Tick
            ring.Balls[i] = DragonFx.Make(transform, "FlameRingBall", DragonFx.Fireball, fireballRadius * 2f, new Color(1f, 1f, 1f, 0f));
        }
        rings.Add(ring);
        return gap;
    }

    private void Remove(int index)
    {
        foreach (Image ball in rings[index].Balls)
            if (ball != null) Destroy(ball.gameObject);
        rings.RemoveAt(index);
    }

    public override void ClearProjectiles()
    {
        for (int i = rings.Count - 1; i >= 0; i--) Remove(i);
    }
}
