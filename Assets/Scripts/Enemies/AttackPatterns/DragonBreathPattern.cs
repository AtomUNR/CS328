using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Dragon attack 3: TRIPLE BREATH.
///
/// All three heads breathe a beam of fire at you. Thin lines show where each beam is aimed; they follow you for a
/// moment, then LOCK and glow red, then the beams blaze. The beams are aimed a little to either side of you, so the
/// safe places are the narrow corridors BETWEEN the beams and outside them, not the spot you were standing on.
/// In the finale all five heads' worth of fire come at once.
/// </summary>
public sealed class DragonBreathPattern : EnemyAttackPattern
{
    [Header("Volleys")]
    [SerializeField, Min(0.5f)] private float volleyEvery = 2.6f;
    [SerializeField, Min(0.4f)] private float warningTime = 1.25f;
    [SerializeField, Range(0.1f, 0.9f)] private float trackFraction = 0.5f;
    [SerializeField, Min(0f)] private float trackSpeed = 260f;
    [SerializeField, Min(0.1f)] private float blazeTime = 0.55f;

    [Header("Beams")]
    [SerializeField, Min(6f)] private float beamHalfWidth = 22f;
    [SerializeField, Min(20f)] private float aimOffset = 125f;       // gap between neighbouring beams, measured ACROSS the beams
    [SerializeField, Min(20f)] private float headSpacing = 135f;     // distance between the heads at the top
    [SerializeField, Range(3, 5)] private int finaleBeams = 5;

    [Header("Finale")]
    [SerializeField, Min(1f)] private float finaleStart = 11.5f;
    [SerializeField, Range(0.4f, 1f)] private float finaleVolleyScale = 0.78f;

    private sealed class Beam
    {
        public Vector2 Origin, Target;
        public float Offset;            // sideways offset from the player's position
        public Image Line, Glow, Core;
    }

    private sealed class Volley
    {
        public readonly List<Beam> Beams = new List<Beam>();
        public float Age;
    }

    private readonly List<Volley> volleys = new List<Volley>();
    private DodgePhaseController owner;
    private RectTransform arena;
    private float volleyTimer, elapsed;

    private static readonly Color Orange = new Color(1f, 0.7f, 0.25f, 1f);
    private static readonly Color Red = new Color(1f, 0.22f, 0.08f, 1f);
    private static readonly Color Bright = new Color(1f, 0.93f, 0.6f, 1f);

    public override void Initialize(DodgePhaseController controller, RectTransform arenaArea)
    {
        owner = controller;
        arena = arenaArea;
        volleyTimer = 0.7f;
        elapsed = 0f;
        ClearProjectiles();
    }

    public override void Tick(float deltaTime, Vector2 essenceBefore, Vector2 essenceAfter, float essenceRadius)
    {
        if (owner == null || arena == null || deltaTime <= 0f) return;
        float halfW = arena.rect.width * 0.5f, halfH = arena.rect.height * 0.5f;
        elapsed += deltaTime;
        bool finale = elapsed >= finaleStart;

        volleyTimer -= deltaTime;
        if (volleyTimer <= 0f)
        {
            volleyTimer += volleyEvery * (finale ? finaleVolleyScale : 1f);
            StartVolley(halfH, essenceAfter, finale ? finaleBeams : 3);
        }

        for (int i = volleys.Count - 1; i >= 0; i--)
        {
            Volley v = volleys[i];
            v.Age += deltaTime;
            float t = Mathf.Clamp01(v.Age / warningTime);
            bool locked = t >= trackFraction;
            bool blazing = v.Age >= warningTime && v.Age < warningTime + blazeTime;
            float fade = Mathf.Clamp01((warningTime + blazeTime + 0.25f - v.Age) / 0.25f);

            foreach (Beam b in v.Beams)
            {
                if (!locked)
                {
                    b.Target = Vector2.MoveTowards(b.Target, AimPoint(essenceAfter, halfH, b.Offset), trackSpeed * deltaTime);
                }
                Vector2 dir = (b.Target - b.Origin).normalized;
                float length = Mathf.Max(halfW, halfH) * 2.4f;
                float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
                Vector2 middle = b.Origin + dir * length * 0.5f;

                float width = blazing ? beamHalfWidth * 2f : Mathf.Lerp(3f, 7f, t);
                Place(b.Line, middle, length, width, angle);
                b.Line.color = blazing ? new Color(Orange.r, Orange.g, Orange.b, 0.95f) : (locked ? new Color(Red.r, Red.g, Red.b, 0.35f + 0.5f * t) : new Color(Orange.r, Orange.g, Orange.b, 0.2f + 0.3f * t));
                if (v.Age >= warningTime + blazeTime) b.Line.color = new Color(Orange.r, Orange.g, Orange.b, 0.9f * fade);

                Place(b.Core, middle, length, width * 0.45f, angle);
                b.Core.enabled = v.Age >= warningTime;
                b.Core.color = new Color(Bright.r, Bright.g, Bright.b, fade);

                // A glow at the head while it charges.
                b.Glow.rectTransform.anchoredPosition = b.Origin;
                float glowSize = Mathf.Lerp(10f, 64f, t);
                b.Glow.rectTransform.sizeDelta = Vector2.one * glowSize;
                b.Glow.color = new Color(Red.r, Mathf.Lerp(0.6f, 0.25f, t), 0.1f, v.Age < warningTime + blazeTime ? 0.55f : 0.55f * fade);

                if (blazing)
                {
                    Vector2 toEssence = essenceAfter - b.Origin;
                    float along = Vector2.Dot(toEssence, dir);
                    float across = Mathf.Abs(dir.x * toEssence.y - dir.y * toEssence.x);
                    if (along > 0f && across < beamHalfWidth + essenceRadius * 0.6f) owner.TryTakeHit();
                }
            }

            if (v.Age >= warningTime + blazeTime + 0.25f) RemoveVolley(i);
        }
    }

    private void StartVolley(float halfH, Vector2 player, int count)
    {
        var v = new Volley();
        for (int i = 0; i < count; i++)
        {
            float k = i - (count - 1) * 0.5f;
            var beam = new Beam
            {
                Origin = new Vector2(k * headSpacing, halfH + 12f),
                Offset = k * aimOffset
            };
            beam.Target = AimPoint(player, halfH, beam.Offset);
            beam.Line = DragonFx.Make(transform, "BreathBeam", HazardFx.Square, 0f, new Color(Orange.r, Orange.g, Orange.b, 0.2f));
            beam.Core = DragonFx.Make(transform, "BreathCore", HazardFx.Square, 0f, Bright);
            beam.Core.enabled = false;
            beam.Glow = DragonFx.Make(transform, "BreathGlow", DragonFx.Disc, 10f, new Color(Red.r, 0.6f, 0.1f, 0.5f));
            v.Beams.Add(beam);
        }
        volleys.Add(v);
    }

    // The beams are spread sideways relative to the line from the middle head to you, so the gap between them is
    // the same however far round the arena you are standing.
    private Vector2 AimPoint(Vector2 player, float halfH, float offset)
    {
        Vector2 toPlayer = player - new Vector2(0f, halfH + 12f);
        Vector2 dir = toPlayer.sqrMagnitude < 1f ? Vector2.down : toPlayer.normalized;
        return player + new Vector2(-dir.y, dir.x) * offset;
    }

    private static void Place(Image image, Vector2 middle, float length, float width, float angle)
    {
        image.rectTransform.sizeDelta = new Vector2(length, width);
        image.rectTransform.anchoredPosition = middle;
        image.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
    }

    private void RemoveVolley(int index)
    {
        foreach (Beam b in volleys[index].Beams)
        {
            if (b.Line != null) Destroy(b.Line.gameObject);
            if (b.Core != null) Destroy(b.Core.gameObject);
            if (b.Glow != null) Destroy(b.Glow.gameObject);
        }
        volleys.RemoveAt(index);
    }

    public override void ClearProjectiles()
    {
        for (int i = volleys.Count - 1; i >= 0; i--) RemoveVolley(i);
    }
}
