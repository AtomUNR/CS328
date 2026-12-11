using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Frost Acolyte attack 2: DEEP FREEZE. Mechanic: the whole arena is frozen and slows you; only a few warm
/// spots let you move normally. The warm spots keep moving (the next ones show up as faint rings first), so you
/// hop between them while icicles fall on your column. In the last seconds the warm spots shrink.
/// </summary>
public sealed class DeepFreezePattern : EnemyAttackPattern
{
    [SerializeField, Range(0.1f, 1f)] private float slowFactor = 0.42f;
    [SerializeField, Range(1, 4)] private int warmCount = 3;
    [SerializeField, Min(30f)] private float warmRadius = 90f;
    [SerializeField, Min(30f)] private float finaleRadius = 58f;
    [SerializeField, Min(1f)] private float moveEvery = 4.4f;
    [SerializeField, Min(0.3f)] private float moveWarning = 1.5f;
    [SerializeField, Min(50f)] private float moveReach = 230f;       // the next spot is never further than this from the old one
    [SerializeField, Min(0.2f)] private float icicleInterval = 0.62f;
    [SerializeField, Min(0.2f)] private float icicleWarning = 0.5f;
    [SerializeField, Min(100f)] private float icicleSpeed = 1250f;
    [SerializeField, Min(1f)] private float finaleStart = 14.5f;

    private sealed class Spot { public Image Now, Next; public Vector2 Position, Upcoming; public bool HasUpcoming; }
    private sealed class Icicle { public Image Stripe, Spike; public float X, Y, Age; public bool Falling; }

    private readonly List<Spot> spots = new List<Spot>();
    private readonly List<Icicle> icicles = new List<Icicle>();
    private DodgePhaseController owner;
    private RectTransform arena;
    private Image veil;
    private float elapsed, moveTimer, icicleTimer;

    private static readonly Color Ice = new Color32(110, 175, 236, 255);
    private static readonly Color IceLight = new Color32(214, 240, 255, 255);
    private static readonly Color Warm = new Color32(255, 214, 150, 255);

    public override void Initialize(DodgePhaseController controller, RectTransform arenaArea)
    {
        owner = controller;
        arena = arenaArea;
        elapsed = 0f;
        moveTimer = moveEvery;
        icicleTimer = 1.2f;
        ClearProjectiles();
        veil = DragonFx.Make(transform, "FreezeVeil", HazardFx.Square, 0f, new Color(Ice.r, Ice.g, Ice.b, 0.16f));
        veil.rectTransform.sizeDelta = arena.rect.size + new Vector2(40f, 40f);
        float halfW = arena.rect.width * 0.5f, halfH = arena.rect.height * 0.5f;
        // Start with one under you (the middle) and the rest spread out.
        for (int i = 0; i < warmCount; i++)
        {
            var spot = new Spot();
            spot.Position = i == 0 ? Vector2.zero : new Vector2(Mathf.Lerp(-halfW * 0.6f, halfW * 0.6f, (i % 2 == 0 ? 0.15f : 0.85f)) + Random.Range(-60f, 60f),
                Random.Range(-halfH * 0.5f, halfH * 0.5f));
            spot.Now = DragonFx.Make(transform, "WarmSpot", DragonFx.Disc, warmRadius * 2f, new Color(Warm.r, Warm.g, Warm.b, 0.3f));
            spot.Next = DragonFx.Make(transform, "WarmSpotNext", HazardFx.ThinRing, warmRadius * 2f, new Color(Warm.r, Warm.g, Warm.b, 0f));
            spots.Add(spot);
        }
    }

    public override void Tick(float deltaTime, Vector2 essenceBefore, Vector2 essenceAfter, float essenceRadius)
    {
        if (owner == null || arena == null || deltaTime <= 0f) return;
        float halfW = arena.rect.width * 0.5f, halfH = arena.rect.height * 0.5f;
        elapsed += deltaTime;
        bool finale = elapsed >= finaleStart;
        float radius = finale ? finaleRadius : warmRadius;

        moveTimer -= deltaTime;
        foreach (Spot s in spots)
        {
            // Pick the next place a little before the move so it can be read.
            if (!s.HasUpcoming && moveTimer <= moveWarning)
            {
                Vector2 next = s.Position + Random.insideUnitCircle.normalized * Random.Range(moveReach * 0.5f, moveReach);
                next.x = Mathf.Clamp(next.x, -halfW + radius, halfW - radius);
                next.y = Mathf.Clamp(next.y, -halfH + radius, halfH - radius);
                s.Upcoming = next;
                s.HasUpcoming = true;
                s.Next.rectTransform.anchoredPosition = next;
            }
        }
        if (moveTimer <= 0f)
        {
            moveTimer += moveEvery;
            foreach (Spot s in spots) { if (s.HasUpcoming) s.Position = s.Upcoming; s.HasUpcoming = false; }
        }

        bool warmHere = false;
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 6f);
        foreach (Spot s in spots)
        {
            s.Now.rectTransform.anchoredPosition = s.Position;
            s.Now.rectTransform.sizeDelta = Vector2.one * radius * 2f;
            s.Now.color = new Color(Warm.r, Warm.g, Warm.b, 0.22f + 0.1f * pulse);
            s.Next.rectTransform.sizeDelta = Vector2.one * radius * 2f;
            float warn = s.HasUpcoming ? Mathf.Clamp01(1f - moveTimer / moveWarning) : 0f;
            s.Next.color = new Color(Warm.r, Warm.g, Warm.b, 0.15f + 0.65f * warn);
            if (!s.HasUpcoming) s.Next.color = new Color(Warm.r, Warm.g, Warm.b, 0f);
            if ((essenceAfter - s.Position).sqrMagnitude <= radius * radius) warmHere = true;
        }
        owner.MoveSpeedScale = warmHere ? 1f : slowFactor;
        veil.color = new Color(Ice.r, Ice.g, Ice.b, 0.14f + 0.05f * Mathf.Sin(Time.time * 1.5f));

        icicleTimer -= deltaTime;
        if (icicleTimer <= 0f)
        {
            icicleTimer += icicleInterval * (finale ? 0.55f : 1f);
            var icicle = new Icicle { X = Mathf.Clamp(essenceAfter.x + Random.Range(-40f, 40f), -halfW + 12f, halfW - 12f), Y = halfH + 40f };
            icicle.Stripe = DragonFx.Make(transform, "IcicleWarning", HazardFx.Square, 0f, new Color(IceLight.r, IceLight.g, IceLight.b, 0.2f));
            icicle.Stripe.rectTransform.sizeDelta = new Vector2(22f, arena.rect.height);
            icicle.Stripe.rectTransform.anchoredPosition = new Vector2(icicle.X, 0f);
            icicle.Spike = DragonFx.Make(transform, "Icicle", HazardFx.Square, 0f, IceLight);
            icicle.Spike.rectTransform.sizeDelta = new Vector2(14f, 46f);
            icicle.Spike.enabled = false;
            icicles.Add(icicle);
        }

        for (int i = icicles.Count - 1; i >= 0; i--)
        {
            Icicle ic = icicles[i];
            ic.Age += deltaTime;
            if (!ic.Falling)
            {
                ic.Stripe.color = new Color(IceLight.r, IceLight.g, IceLight.b, 0.1f + 0.3f * Mathf.Clamp01(ic.Age / icicleWarning));
                if (ic.Age >= icicleWarning) { ic.Falling = true; ic.Spike.enabled = true; }
                continue;
            }
            ic.Y -= icicleSpeed * deltaTime;
            ic.Spike.rectTransform.anchoredPosition = new Vector2(ic.X, ic.Y);
            ic.Stripe.color = new Color(IceLight.r, IceLight.g, IceLight.b, 0.1f);
            if (Mathf.Abs(essenceAfter.x - ic.X) < 7f + essenceRadius && Mathf.Abs(essenceAfter.y - ic.Y) < 23f + essenceRadius)
                owner.TryTakeHit();
            if (ic.Y < -halfH - 60f) RemoveIcicle(i);
        }
    }

    private void RemoveIcicle(int index)
    {
        Icicle ic = icicles[index];
        if (ic.Stripe != null) Destroy(ic.Stripe.gameObject);
        if (ic.Spike != null) Destroy(ic.Spike.gameObject);
        icicles.RemoveAt(index);
    }

    public override void ClearProjectiles()
    {
        for (int i = icicles.Count - 1; i >= 0; i--) RemoveIcicle(i);
        foreach (Spot s in spots)
        {
            if (s.Now != null) Destroy(s.Now.gameObject);
            if (s.Next != null) Destroy(s.Next.gameObject);
        }
        spots.Clear();
        if (veil != null) Destroy(veil.gameObject);
        veil = null;
        if (owner != null) owner.MoveSpeedScale = 1f;
    }
}
