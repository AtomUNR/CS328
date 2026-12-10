using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Frost Acolyte attack: FROSTFIELD. Mechanic: ice that SLOWS you.
/// Frost pools freeze over parts of the arena. Standing in one slows the essence to a crawl, while icicles (marked
/// by a pale stripe first) fall on the column you are in. Staying out of the ice, or crossing it quickly between
/// icicles, is the whole game.
/// </summary>
public sealed class FrostfieldPattern : EnemyAttackPattern
{
    [SerializeField, Min(0.5f)] private float poolInterval = 2.0f;
    [SerializeField, Range(1, 4)] private int maxPools = 3;
    [SerializeField, Min(20f)] private float poolRadius = 72f;
    [SerializeField, Min(1f)] private float poolLifetime = 6f;
    [SerializeField, Range(0.1f, 1f)] private float slowFactor = 0.38f;
    [SerializeField, Min(0.2f)] private float icicleInterval = 0.75f;
    [SerializeField, Min(0.2f)] private float icicleWarning = 0.55f;
    [SerializeField, Min(100f)] private float icicleSpeed = 1100f;

    private sealed class Pool { public Image Picture; public float Age; public Vector2 Position; }
    private sealed class Icicle { public Image Stripe, Spike; public float X, Age, Y; public bool Falling; }

    private readonly List<Pool> pools = new List<Pool>();
    private readonly List<Icicle> icicles = new List<Icicle>();
    private DodgePhaseController owner;
    private RectTransform arena;
    private float poolTimer, icicleTimer;

    private static readonly Color Ice = new Color32(110, 175, 236, 255);
    private static readonly Color IceLight = new Color32(214, 240, 255, 255);

    public override void Initialize(DodgePhaseController controller, RectTransform arenaArea)
    {
        owner = controller;
        arena = arenaArea;
        poolTimer = 0f;
        icicleTimer = 0.6f;
        ClearProjectiles();
    }

    public override void Tick(float deltaTime, Vector2 essenceBefore, Vector2 essenceAfter, float essenceRadius)
    {
        if (owner == null || arena == null || deltaTime <= 0f) return;
        float halfW = arena.rect.width * 0.5f, halfH = arena.rect.height * 0.5f;

        poolTimer -= deltaTime;
        if (poolTimer <= 0f)
        {
            poolTimer += poolInterval;
            if (pools.Count >= maxPools) RemovePool(0);
            // Mostly near the player, so the ice is always a decision, not scenery.
            Vector2 at = essenceAfter + Random.insideUnitCircle * poolRadius * 1.4f;
            at.x = Mathf.Clamp(at.x, -halfW + poolRadius * 0.6f, halfW - poolRadius * 0.6f);
            at.y = Mathf.Clamp(at.y, -halfH + poolRadius * 0.6f, halfH - poolRadius * 0.6f);
            var pool = new Pool { Position = at };
            pool.Picture = DragonFx.Make(transform, "FrostPool", DragonFx.Disc, poolRadius * 2f, new Color(Ice.r, Ice.g, Ice.b, 0f));
            pool.Picture.rectTransform.anchoredPosition = at;
            pools.Add(pool);
        }

        bool onIce = false;
        for (int i = pools.Count - 1; i >= 0; i--)
        {
            Pool p = pools[i];
            p.Age += deltaTime;
            if (p.Age >= poolLifetime) { RemovePool(i); continue; }
            float grow = Mathf.Clamp01(p.Age / 0.7f);             // forming: harmless until it has frozen
            float fade = Mathf.Clamp01((poolLifetime - p.Age) / 0.6f);
            p.Picture.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.3f, 1f, grow);
            p.Picture.color = new Color(Ice.r, Ice.g, Ice.b, (grow < 1f ? 0.18f : 0.42f) * fade);
            if (grow >= 1f && (essenceAfter - p.Position).sqrMagnitude <= poolRadius * poolRadius) onIce = true;
        }
        owner.MoveSpeedScale = onIce ? slowFactor : 1f;

        icicleTimer -= deltaTime;
        if (icicleTimer <= 0f)
        {
            icicleTimer += icicleInterval;
            var icicle = new Icicle { X = Mathf.Clamp(essenceAfter.x + Random.Range(-45f, 45f), -halfW + 12f, halfW - 12f), Y = halfH + 40f };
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
                float t = Mathf.Clamp01(ic.Age / icicleWarning);
                ic.Stripe.color = new Color(IceLight.r, IceLight.g, IceLight.b, 0.1f + 0.3f * t);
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

    private void RemovePool(int index)
    {
        if (pools[index].Picture != null) Destroy(pools[index].Picture.gameObject);
        pools.RemoveAt(index);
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
        for (int i = pools.Count - 1; i >= 0; i--) RemovePool(i);
        for (int i = icicles.Count - 1; i >= 0; i--) RemoveIcicle(i);
        if (owner != null) owner.MoveSpeedScale = 1f;
    }
}
