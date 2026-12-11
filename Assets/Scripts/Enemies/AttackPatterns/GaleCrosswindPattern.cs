using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Gale Acolyte attack: CROSSWIND. Mechanic: a wind that moves the essence, in two alternating phases.
/// 1) CROSSWIND: the wind blows left, then right (streaks and an arrow show which way, with a short warning before
///    every change). Feather blades ride the wind in from the upwind side, and every few seconds a FAN of blades
///    is aimed at where you are standing, so you are pushed toward the wall and have to slip between them.
/// 2) CYCLONE: the wind stops and a cyclone opens somewhere in the arena (a ring marks it first). It PULLS you in,
///    its core hurts, and two rings of blades spin around it in opposite directions. Fight the pull, thread the
///    gaps between the blades, and stay out of the middle until it dies down.
/// </summary>
public sealed class GaleCrosswindPattern : EnemyAttackPattern
{
    [Header("Crosswind")]
    [SerializeField, Min(0.5f)] private float windPeriod = 2.2f;
    [SerializeField, Min(0.1f)] private float warningTime = 0.55f;
    [SerializeField, Min(0f)] private float pushSpeed = 150f;
    [SerializeField, Min(0.1f)] private float bladeInterval = 0.5f;
    [SerializeField, Min(50f)] private float bladeSpeed = 350f;
    [SerializeField, Min(4f)] private float bladeRadius = 13f;
    [SerializeField, Min(1f)] private float windPhaseDuration = 5.2f;

    [Header("Aimed fans")]
    [SerializeField, Min(0.5f)] private float fanInterval = 2.4f;
    [SerializeField, Range(2, 7)] private int fanBlades = 5;
    [SerializeField, Min(10f)] private float fanSpread = 55f;

    [Header("Cyclone")]
    [SerializeField, Min(0.2f)] private float cycloneWarning = 0.9f;
    [SerializeField, Min(1f)] private float cycloneActive = 3.0f;
    [SerializeField, Min(50f)] private float pullRadius = 200f;
    [SerializeField, Min(0f)] private float pullSpeed = 170f;
    [SerializeField, Min(4f)] private float coreRadius = 22f;
    [SerializeField, Min(20f)] private float innerOrbit = 80f;
    [SerializeField, Min(40f)] private float outerOrbit = 135f;
    [SerializeField, Range(2, 8)] private int bladesPerRing = 4;
    [SerializeField] private float innerSpin = 2.4f;      // radians a second (clockwise if negative)
    [SerializeField] private float outerSpin = -1.9f;

    private sealed class Blade
    {
        public Image Picture;
        public float X, Y;
        public float Vx, Vy;      // fan blades fly their own way; Vx == 0 means "rides the wind"
    }

    private sealed class Orbiter { public Image Picture; public float Angle, Radius, Speed; }

    private enum Mode { Wind, CycloneWarning, CycloneActive }

    private readonly List<Blade> blades = new List<Blade>();
    private readonly List<Image> streaks = new List<Image>();
    private readonly List<Orbiter> orbiters = new List<Orbiter>();
    private DodgePhaseController owner;
    private RectTransform arena;
    private float windTimer, bladeTimer, fanTimer, modeTimer;
    private float direction = 1f;         // +1 blows right, -1 blows left
    private bool warning;
    private Mode mode;
    private Vector2 cycloneCenter;
    private Image arrow, field, core;

    private static readonly Color Teal = new Color32(70, 190, 178, 255);
    private static readonly Color TealLight = new Color32(190, 245, 235, 255);
    private static readonly Color TealDark = new Color32(30, 120, 118, 255);

    public override void Initialize(DodgePhaseController controller, RectTransform arenaArea)
    {
        owner = controller;
        arena = arenaArea;
        direction = Random.value < 0.5f ? -1f : 1f;
        windTimer = 0f;
        bladeTimer = 0.4f;
        fanTimer = 1.4f;
        modeTimer = 0f;
        mode = Mode.Wind;
        warning = false;
        ClearProjectiles();
        for (int i = 0; i < 9; i++)
        {
            Image streak = DragonFx.Make(transform, "WindStreak", HazardFx.Square, 0f, new Color(TealLight.r, TealLight.g, TealLight.b, 0.5f));
            streak.rectTransform.sizeDelta = new Vector2(46f, 3f);
            streak.rectTransform.anchoredPosition = new Vector2(Random.Range(-arena.rect.width, arena.rect.width) * 0.5f,
                Mathf.Lerp(-arena.rect.height, arena.rect.height, (i + 0.5f) / 9f) * 0.5f);
            streaks.Add(streak);
        }
        arrow = DragonFx.Make(transform, "WindArrow", HazardFx.Square, 40f, new Color(Teal.r, Teal.g, Teal.b, 0f));
        arrow.rectTransform.sizeDelta = new Vector2(70f, 8f);
    }

    public override void Tick(float deltaTime, Vector2 essenceBefore, Vector2 essenceAfter, float essenceRadius)
    {
        if (owner == null || arena == null || deltaTime <= 0f) return;
        float halfW = arena.rect.width * 0.5f, halfH = arena.rect.height * 0.5f;

        modeTimer += deltaTime;
        switch (mode)
        {
            case Mode.Wind:
                if (modeTimer >= windPhaseDuration) BeginCyclone(halfW, halfH, essenceAfter);
                break;
            case Mode.CycloneWarning:
                if (modeTimer >= cycloneWarning) { mode = Mode.CycloneActive; modeTimer = 0f; }
                break;
            case Mode.CycloneActive:
                if (modeTimer >= cycloneActive) EndCyclone();
                break;
        }

        bool windy = mode == Mode.Wind;
        windTimer += deltaTime;
        warning = windy && windTimer > windPeriod - warningTime;
        if (windTimer >= windPeriod)
        {
            windTimer = 0f;
            direction = -direction;
        }
        // During the warning the wind drops, so the change of direction is never a surprise shove.
        float strength = windy && !warning ? 1f : 0f;
        Vector2 push = new Vector2(direction * pushSpeed * strength * deltaTime, 0f);
        if (push.x != 0f) owner.PushEssence(push);

        // The arrow at the top shows where the wind is going; it flashes during the warning, pointing the NEW way.
        float shown = warning ? -direction : direction;
        arrow.rectTransform.anchoredPosition = new Vector2(shown * 40f, halfH - 14f);
        arrow.color = !windy ? new Color(Teal.r, Teal.g, Teal.b, 0f)
            : new Color(Teal.r, Teal.g, Teal.b, warning ? (Mathf.Sin(Time.time * 30f) > 0f ? 1f : 0.2f) : 0.8f);

        foreach (Image streak in streaks)
        {
            Vector2 p = streak.rectTransform.anchoredPosition;
            p.x += direction * strength * (bladeSpeed * 0.8f) * deltaTime;
            if (p.x > halfW + 30f) p.x = -halfW - 30f;
            if (p.x < -halfW - 30f) p.x = halfW + 30f;
            streak.rectTransform.anchoredPosition = p;
            streak.color = new Color(TealLight.r, TealLight.g, TealLight.b, windy ? 0.15f + 0.4f * strength : 0.1f);
        }

        if (windy && !warning)
        {
            bladeTimer -= deltaTime;
            if (bladeTimer <= 0f)
            {
                bladeTimer += bladeInterval;
                SpawnBlade(-direction * (halfW + bladeRadius),
                    Mathf.Clamp(essenceAfter.y + Random.Range(-90f, 90f), -halfH + bladeRadius, halfH - bladeRadius), 0f, 0f);
            }
            fanTimer -= deltaTime;
            if (fanTimer <= 0f)
            {
                fanTimer += fanInterval;
                SpawnFan(halfW, halfH, essenceAfter);
            }
        }

        float hit = bladeRadius + essenceRadius;
        for (int i = blades.Count - 1; i >= 0; i--)
        {
            Blade b = blades[i];
            b.X += (b.Vx != 0f ? b.Vx : direction * bladeSpeed) * deltaTime;
            b.Y += b.Vy * deltaTime;
            b.Picture.rectTransform.anchoredPosition = new Vector2(b.X, b.Y);
            if (Mathf.Abs(b.X) > halfW + bladeRadius * 2f || Mathf.Abs(b.Y) > halfH + bladeRadius * 3f)
            {
                Destroy(b.Picture.gameObject);
                blades.RemoveAt(i);
                continue;
            }
            if ((essenceAfter - new Vector2(b.X, b.Y)).sqrMagnitude <= hit * hit) owner.TryTakeHit();
        }

        TickCyclone(deltaTime, essenceAfter, essenceRadius, hit);
    }

    // ------------------------------------------------------------------------------------------ blades and fans

    private void SpawnBlade(float x, float y, float vx, float vy)
    {
        var blade = new Blade { X = x, Y = y, Vx = vx, Vy = vy };
        blade.Picture = DragonFx.Make(transform, "FeatherBlade", HazardFx.Square, bladeRadius * 1.6f, TealLight);
        blade.Picture.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        blades.Add(blade);
    }

    // A fan from the upwind side, aimed at a band around where the essence is now: stand still and the middle ones
    // find you, run and the outer ones catch you.
    private void SpawnFan(float halfW, float halfH, Vector2 target)
    {
        float startX = -direction * (halfW + bladeRadius);
        float startY = Random.Range(-halfH * 0.8f, halfH * 0.8f);
        float speed = bladeSpeed * 1.05f;
        float travel = Mathf.Max(0.3f, Mathf.Abs(target.x - startX) / speed);
        for (int i = 0; i < fanBlades; i++)
        {
            float k = i - (fanBlades - 1) * 0.5f;
            float aimY = Mathf.Clamp(target.y + k * fanSpread, -halfH, halfH);
            SpawnBlade(startX, startY, direction * speed, (aimY - startY) / travel);
        }
    }

    // ------------------------------------------------------------------------------------------ cyclone

    private void BeginCyclone(float halfW, float halfH, Vector2 essence)
    {
        mode = Mode.CycloneWarning;
        modeTimer = 0f;
        // Opens beside the essence: close enough that its pull reaches you, but not on top of you (the outer
        // ring of blades is 135 wide, so you start just outside it). The rings need room, so keep it near the middle.
        float side = Random.value < 0.5f ? -1f : 1f;
        if (Mathf.Abs(essence.x + side * 170f) > halfW * 0.85f) side = -side;
        cycloneCenter = new Vector2(essence.x + side * Random.Range(150f, 190f),
            Mathf.Clamp(essence.y * 0.4f + Random.Range(-30f, 30f), -halfH * 0.35f, halfH * 0.35f));
        field = DragonFx.Make(transform, "CycloneField", DragonFx.Disc, pullRadius * 2f, new Color(Teal.r, Teal.g, Teal.b, 0.1f));
        field.rectTransform.anchoredPosition = cycloneCenter;
        core = DragonFx.Make(transform, "CycloneCore", DragonFx.Disc, coreRadius * 2f, TealDark);
        core.rectTransform.anchoredPosition = cycloneCenter;
        for (int ring = 0; ring < 2; ring++)
        {
            float radius = ring == 0 ? innerOrbit : outerOrbit;
            float spin = ring == 0 ? innerSpin : outerSpin;
            for (int i = 0; i < bladesPerRing; i++)
            {
                var orbiter = new Orbiter { Radius = radius, Speed = spin, Angle = (i + ring * 0.5f) * Mathf.PI * 2f / bladesPerRing };
                orbiter.Picture = DragonFx.Make(transform, "CycloneBlade", HazardFx.Square, bladeRadius * 1.6f, TealLight);
                orbiter.Picture.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                orbiters.Add(orbiter);
            }
        }
        // Wind blades still in flight are swept away so the cyclone is the only thing to read.
        foreach (Blade b in blades) if (b.Picture != null) Destroy(b.Picture.gameObject);
        blades.Clear();
    }

    private void EndCyclone()
    {
        mode = Mode.Wind;
        modeTimer = 0f;
        windTimer = 0f;
        bladeTimer = 0.8f;
        fanTimer = 1.6f;
        direction = -direction;
        ClearCyclone();
    }

    private void TickCyclone(float deltaTime, Vector2 essence, float essenceRadius, float bladeHit)
    {
        if (mode == Mode.Wind || field == null) return;
        bool active = mode == Mode.CycloneActive;
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 18f);
        field.color = new Color(Teal.r, Teal.g, Teal.b, active ? 0.14f : 0.05f + 0.12f * pulse);
        core.color = active ? TealDark : new Color(TealDark.r, TealDark.g, TealDark.b, 0.3f + 0.5f * pulse);

        foreach (Orbiter o in orbiters)
        {
            // Blades only appear (fade in) during the warning so nothing is solid before the cyclone is.
            o.Angle += o.Speed * deltaTime;
            Vector2 position = cycloneCenter + new Vector2(Mathf.Cos(o.Angle), Mathf.Sin(o.Angle)) * o.Radius;
            o.Picture.rectTransform.anchoredPosition = position;
            o.Picture.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f + o.Angle * Mathf.Rad2Deg);
            o.Picture.color = new Color(TealLight.r, TealLight.g, TealLight.b, active ? 1f : 0.3f);
            if (active && (essence - position).sqrMagnitude <= bladeHit * bladeHit) owner.TryTakeHit();
        }
        if (!active) return;

        Vector2 toCenter = cycloneCenter - essence;
        float distance = toCenter.magnitude;
        if (distance < pullRadius && distance > 1f)
        {
            float pull = pullSpeed * (1f - distance / pullRadius);
            owner.PushEssence(toCenter / distance * pull * deltaTime);
        }
        if (distance <= coreRadius + essenceRadius) owner.TryTakeHit();
    }

    private void ClearCyclone()
    {
        foreach (Orbiter o in orbiters) if (o.Picture != null) Destroy(o.Picture.gameObject);
        orbiters.Clear();
        if (field != null) Destroy(field.gameObject);
        if (core != null) Destroy(core.gameObject);
        field = null;
        core = null;
    }

    public override void ClearProjectiles()
    {
        foreach (Blade b in blades) if (b.Picture != null) Destroy(b.Picture.gameObject);
        blades.Clear();
        foreach (Image s in streaks) if (s != null) Destroy(s.gameObject);
        streaks.Clear();
        if (arrow != null) Destroy(arrow.gameObject);
        ClearCyclone();
    }
}
