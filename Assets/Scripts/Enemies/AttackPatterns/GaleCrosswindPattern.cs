using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Gale Acolyte attack: CROSSWIND. Mechanic: a wind that PUSHES the essence sideways.
/// The wind blows left, then right (the streaks and arrows show which way, with a short warning before every
/// change). Feather blades ride the wind in from the upwind side, so you are pushed toward the wall they are
/// heading for and have to slip up or down between them.
/// </summary>
public sealed class GaleCrosswindPattern : EnemyAttackPattern
{
    [SerializeField, Min(0.5f)] private float windPeriod = 2.6f;
    [SerializeField, Min(0.1f)] private float warningTime = 0.7f;
    [SerializeField, Min(0f)] private float pushSpeed = 120f;
    [SerializeField, Min(0.1f)] private float bladeInterval = 0.5f;
    [SerializeField, Min(50f)] private float bladeSpeed = 300f;
    [SerializeField, Min(4f)] private float bladeRadius = 13f;

    private sealed class Blade { public Image Picture; public float X, Y; }

    private readonly List<Blade> blades = new List<Blade>();
    private readonly List<Image> streaks = new List<Image>();
    private DodgePhaseController owner;
    private RectTransform arena;
    private float windTimer, bladeTimer;
    private float direction = 1f;         // +1 blows right, -1 blows left
    private bool warning;
    private Image arrow;

    private static readonly Color Teal = new Color32(70, 190, 178, 255);
    private static readonly Color TealLight = new Color32(190, 245, 235, 255);

    public override void Initialize(DodgePhaseController controller, RectTransform arenaArea)
    {
        owner = controller;
        arena = arenaArea;
        direction = Random.value < 0.5f ? -1f : 1f;
        windTimer = 0f;
        bladeTimer = 0.4f;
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

        windTimer += deltaTime;
        warning = windTimer > windPeriod - warningTime;
        if (windTimer >= windPeriod)
        {
            windTimer = 0f;
            direction = -direction;
        }
        // During the warning the wind drops, so the change of direction is never a surprise shove.
        float strength = warning ? 0f : 1f;
        Vector2 push = new Vector2(direction * pushSpeed * strength * deltaTime, 0f);
        if (push.x != 0f) owner.PushEssence(push);

        // The arrow at the top shows where the wind is going; it flashes during the warning, pointing the NEW way.
        float shown = warning ? -direction : direction;
        arrow.rectTransform.anchoredPosition = new Vector2(shown * 40f, halfH - 14f);
        arrow.color = new Color(Teal.r, Teal.g, Teal.b, warning ? (Mathf.Sin(Time.time * 30f) > 0f ? 1f : 0.2f) : 0.8f);

        foreach (Image streak in streaks)
        {
            Vector2 p = streak.rectTransform.anchoredPosition;
            p.x += direction * strength * (bladeSpeed * 0.8f) * deltaTime;
            if (p.x > halfW + 30f) p.x = -halfW - 30f;
            if (p.x < -halfW - 30f) p.x = halfW + 30f;
            streak.rectTransform.anchoredPosition = p;
            streak.color = new Color(TealLight.r, TealLight.g, TealLight.b, 0.15f + 0.4f * strength);
        }

        bladeTimer -= deltaTime;
        if (bladeTimer <= 0f && !warning)
        {
            bladeTimer += bladeInterval;
            var blade = new Blade
            {
                X = -direction * (halfW + bladeRadius),
                Y = Mathf.Clamp(essenceAfter.y + Random.Range(-90f, 90f), -halfH + bladeRadius, halfH - bladeRadius)
            };
            blade.Picture = DragonFx.Make(transform, "FeatherBlade", HazardFx.Square, bladeRadius * 1.6f, TealLight);
            blade.Picture.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            blades.Add(blade);
        }

        float hit = bladeRadius + essenceRadius;
        for (int i = blades.Count - 1; i >= 0; i--)
        {
            Blade b = blades[i];
            b.X += direction * bladeSpeed * deltaTime;
            b.Picture.rectTransform.anchoredPosition = new Vector2(b.X, b.Y);
            if (Mathf.Abs(b.X) > halfW + bladeRadius * 2f)
            {
                Destroy(b.Picture.gameObject);
                blades.RemoveAt(i);
                continue;
            }
            if ((essenceAfter - new Vector2(b.X, b.Y)).sqrMagnitude <= hit * hit) owner.TryTakeHit();
        }
    }

    public override void ClearProjectiles()
    {
        foreach (Blade b in blades) if (b.Picture != null) Destroy(b.Picture.gameObject);
        blades.Clear();
        foreach (Image s in streaks) if (s != null) Destroy(s.gameObject);
        streaks.Clear();
        if (arrow != null) Destroy(arrow.gameObject);
    }
}
