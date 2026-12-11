using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Dragon attack 1: SKYFALL.
///
/// The three heads spit fireballs into the sky. Red rings appear on the arena where they will come down; they
/// follow you for a moment, then LOCK and fill up. When the fill is full the fireballs crash down and explode.
/// The blast only hurts if you are still inside the ring, so the trick is to keep moving while the rings track you,
/// then slip out of them once they lock.
/// </summary>
public sealed class DragonSkyfallPattern : EnemyAttackPattern
{
    [Header("Volleys")]
    [SerializeField, Min(0.3f)] private float volleyInterval = 1.9f;
    [SerializeField, Range(1, 5)] private int fireballsPerVolley = 3;
    [SerializeField, Min(0.3f)] private float warningTime = 1.3f;
    [Tooltip("The rings follow the player for this fraction of the warning, then lock in place.")]
    [SerializeField, Range(0f, 1f)] private float trackingFraction = 0.55f;
    [SerializeField, Min(0f)] private float trackingSpeed = 190f;

    [Header("Size (arena units)")]
    [SerializeField, Min(10f)] private float blastRadius = 34f;
    [SerializeField, Min(10f)] private float spread = 95f;

    [Header("Scorched ground")]
    [Tooltip("Where a fireball lands the ground keeps burning for a while, so the arena fills up with fire.")]
    [SerializeField, Min(10f)] private float scorchRadius = 30f;
    [SerializeField, Min(0.5f)] private float scorchLife = 4.2f;
    [SerializeField, Range(1, 14)] private int maxScorch = 9;

    [Header("Finale")]
    [SerializeField, Min(1f)] private float finaleStart = 14f;
    [SerializeField, Range(0.3f, 1f)] private float finaleIntervalScale = 0.7f;
    [SerializeField, Range(0, 4)] private int finaleExtraFireballs = 2;

    [Header("Sounds")]
    [SerializeField] private AudioClip launchSound;
    [SerializeField] private AudioClip impactSound;
    [SerializeField, Range(0f, 1f)] private float soundVolume = 0.7f;

    private sealed class Strike
    {
        public Vector2 Target;
        public Vector2 Offset;          // where this ring sits relative to the player while it is still tracking
        public float Age;
        public bool Landed;
        public float BlastAge;
        public Image Ring, Fill, Ball, Blast;
    }

    private sealed class Scorch { public Image Fire; public Vector2 Position; public float Age; }

    private readonly List<Strike> strikes = new List<Strike>();
    private readonly List<Scorch> scorches = new List<Scorch>();
    private float elapsed;
    private DodgePhaseController owner;
    private RectTransform arena;
    private float volleyTimer;

    public override void Initialize(DodgePhaseController controller, RectTransform arenaArea)
    {
        owner = controller;
        arena = arenaArea;
        volleyTimer = 0f;
        elapsed = 0f;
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
        volleyTimer -= deltaTime;
        if (volleyTimer <= 0f)
        {
            SpawnVolley(essenceAfter, finale ? fireballsPerVolley + finaleExtraFireballs : fireballsPerVolley);
            volleyTimer += volleyInterval * (finale ? finaleIntervalScale : 1f);
        }

        float hitRadius = blastRadius + essenceRadius;
        for (int i = strikes.Count - 1; i >= 0; i--)
        {
            Strike s = strikes[i];
            s.Age += deltaTime;
            float t = Mathf.Clamp01(s.Age / warningTime);

            if (!s.Landed)
            {
                // Follow the player for the first part of the warning, then lock.
                if (t < trackingFraction)
                {
                    Vector2 want = essenceAfter + s.Offset;
                    s.Target = Vector2.MoveTowards(s.Target, ClampToArena(want, blastRadius), trackingSpeed * deltaTime);
                }

                SetPosition(s.Ring, s.Target);
                SetPosition(s.Fill, s.Target);
                bool locked = t >= trackingFraction;
                s.Ring.color = locked ? new Color(1f, 0.25f, 0.1f, 1f) : new Color(1f, 0.7f, 0.3f, 0.75f);
                s.Fill.color = new Color(1f, 0.3f, 0.1f, locked ? 0.45f : 0.2f);
                s.Fill.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.05f, 1f, t);

                // The fireball drops in over the last part of the warning.
                float drop = Mathf.Clamp01((t - 0.7f) / 0.3f);
                float top = arena.rect.height * 0.5f + 40f;
                s.Ball.enabled = t >= 0.7f;
                SetPosition(s.Ball, new Vector2(s.Target.x, Mathf.Lerp(top, s.Target.y, drop * drop)));

                if (t >= 1f)
                {
                    s.Landed = true;
                    s.Ball.enabled = false;
                    s.Ring.enabled = false;
                    s.Fill.enabled = false;
                    s.Blast.enabled = true;
                    SetPosition(s.Blast, s.Target);
                    PlaySfx(impactSound, soundVolume);
                    AddScorch(s.Target);
                    if ((essenceAfter - s.Target).sqrMagnitude <= hitRadius * hitRadius) owner.TryTakeHit();
                }
            }
            else
            {
                s.BlastAge += deltaTime;
                float b = s.BlastAge / 0.3f;
                s.Blast.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.6f, 1.25f, b);
                s.Blast.color = new Color(1f, Mathf.Lerp(0.85f, 0.3f, b), 0.1f, 1f - b);
                // The blast lingers briefly, so walking into it as it explodes still hurts.
                if ((essenceAfter - s.Target).sqrMagnitude <= hitRadius * hitRadius * 0.8f) owner.TryTakeHit();
                if (b >= 1f) Remove(i);
            }
        }

        float burnHit = scorchRadius + essenceRadius * 0.7f;
        for (int i = scorches.Count - 1; i >= 0; i--)
        {
            Scorch c = scorches[i];
            c.Age += deltaTime;
            if (c.Age >= scorchLife) { RemoveScorch(i); continue; }
            float fade = Mathf.Clamp01((scorchLife - c.Age) / 0.6f);
            float flicker = 0.75f + 0.25f * Mathf.Sin(c.Age * 17f + c.Position.x);
            c.Fire.color = new Color(1f, Mathf.Lerp(0.35f, 0.6f, flicker - 0.5f), 0.08f, 0.5f * flicker * fade);
            c.Fire.rectTransform.localScale = Vector3.one * (0.9f + 0.1f * flicker);
            if (fade > 0.3f && (essenceAfter - c.Position).sqrMagnitude <= burnHit * burnHit) owner.TryTakeHit();
        }
    }

    private void AddScorch(Vector2 at)
    {
        if (scorches.Count >= maxScorch) RemoveScorch(0);
        var scorch = new Scorch { Position = at };
        scorch.Fire = DragonFx.Make(transform, "Scorch", DragonFx.Disc, scorchRadius * 2f, new Color(1f, 0.45f, 0.08f, 0.5f));
        scorch.Fire.rectTransform.anchoredPosition = at;
        scorches.Add(scorch);
    }

    private void RemoveScorch(int index)
    {
        if (scorches[index].Fire != null) Destroy(scorches[index].Fire.gameObject);
        scorches.RemoveAt(index);
    }

    private void SpawnVolley(Vector2 player, int count)
    {
        PlaySfx(launchSound, soundVolume);
        for (int i = 0; i < count; i++)
        {
            // The first ring is right on the player; the others are spread around them.
            Vector2 offset = i == 0 ? Vector2.zero : Random.insideUnitCircle.normalized * Random.Range(spread * 0.5f, spread);
            var strike = new Strike { Offset = offset, Target = ClampToArena(player + offset, blastRadius) };
            float size = blastRadius * 2f;
            strike.Fill = DragonFx.Make(transform, "SkyfallFill", DragonFx.Disc, size, new Color(1f, 0.3f, 0.1f, 0.2f));
            strike.Ring = DragonFx.Make(transform, "SkyfallRing", DragonFx.Ring, size, Color.white);
            strike.Ball = DragonFx.Make(transform, "SkyfallBall", DragonFx.Fireball, 30f, Color.white);
            strike.Blast = DragonFx.Make(transform, "SkyfallBlast", DragonFx.Disc, size * 1.1f, Color.white);
            strike.Ball.enabled = false;
            strike.Blast.enabled = false;
            SetPosition(strike.Ring, strike.Target);
            SetPosition(strike.Fill, strike.Target);
            strikes.Add(strike);
        }
    }

    private Vector2 ClampToArena(Vector2 p, float margin)
    {
        float hw = arena.rect.width * 0.5f - margin * 0.5f;
        float hh = arena.rect.height * 0.5f - margin * 0.5f;
        return new Vector2(Mathf.Clamp(p.x, -hw, hw), Mathf.Clamp(p.y, -hh, hh));
    }

    private static void SetPosition(Image image, Vector2 position)
    {
        image.rectTransform.anchoredPosition = position;
    }

    private void Remove(int index)
    {
        Strike s = strikes[index];
        foreach (Image image in new[] { s.Ring, s.Fill, s.Ball, s.Blast })
            if (image != null) Destroy(image.gameObject);
        strikes.RemoveAt(index);
    }

    public override void ClearProjectiles()
    {
        for (int i = strikes.Count - 1; i >= 0; i--) Remove(i);
        for (int i = scorches.Count - 1; i >= 0; i--) RemoveScorch(i);
    }
}
