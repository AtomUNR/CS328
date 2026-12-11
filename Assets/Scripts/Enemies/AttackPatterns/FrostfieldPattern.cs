using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Frost Acolyte attack 1: FROSTFIELD. Mechanic: ice that SLOWS you, and icicles that SHATTER.
/// Frost pools freeze over the arena and keep creeping outward, so the safe floor shrinks. Icicles (marked by a
/// pale stripe and a landing ring) fall near you and burst into a ring of shards where they land; one that lands
/// in a pool shatters the pool too, with a bigger burst. The last few seconds are a barrage.
/// </summary>
public sealed class FrostfieldPattern : EnemyAttackPattern
{
    [SerializeField, Min(0.5f)] private float poolInterval = 1.6f;
    [SerializeField, Range(1, 7)] private int maxPools = 5;
    [SerializeField, Min(20f)] private float poolRadius = 70f;
    [SerializeField, Min(1f)] private float poolLifetime = 7f;
    [SerializeField, Min(0f)] private float poolGrowth = 6f;          // the ice creeps outward this many pixels a second
    [SerializeField, Range(0.1f, 1f)] private float slowFactor = 0.32f;
    [SerializeField, Min(0.2f)] private float icicleInterval = 0.62f;
    [SerializeField, Min(0.2f)] private float icicleWarning = 0.5f;
    [SerializeField, Min(100f)] private float icicleSpeed = 1250f;
    [SerializeField, Range(4, 14)] private int shardCount = 7;
    [SerializeField, Min(50f)] private float shardSpeed = 250f;
    [SerializeField, Min(0.2f)] private float shardLife = 0.8f;
    [SerializeField, Min(1f)] private float finaleStart = 16.5f;
    [SerializeField, Range(0.2f, 1f)] private float finaleIntervalScale = 0.6f;

    private sealed class Pool { public Image Picture; public float Age, Radius; public Vector2 Position; }
    private sealed class Icicle { public Image Stripe, Spike, Mark; public float X, Y, LandY, Age; public bool Falling; }
    private sealed class Shard { public Image Picture; public Vector2 Position, Velocity; public float Age; }

    private readonly List<Pool> pools = new List<Pool>();
    private readonly List<Icicle> icicles = new List<Icicle>();
    private readonly List<Shard> shards = new List<Shard>();
    private DodgePhaseController owner;
    private RectTransform arena;
    private float poolTimer, icicleTimer, elapsed;

    private static readonly Color Ice = new Color32(110, 175, 236, 255);
    private static readonly Color IceLight = new Color32(214, 240, 255, 255);

    public override void Initialize(DodgePhaseController controller, RectTransform arenaArea)
    {
        owner = controller;
        arena = arenaArea;
        poolTimer = 0f;
        icicleTimer = 0.6f;
        elapsed = 0f;
        ClearProjectiles();
    }

    public override void Tick(float deltaTime, Vector2 essenceBefore, Vector2 essenceAfter, float essenceRadius)
    {
        if (owner == null || arena == null || deltaTime <= 0f) return;
        float halfW = arena.rect.width * 0.5f, halfH = arena.rect.height * 0.5f;
        elapsed += deltaTime;
        bool finale = elapsed >= finaleStart;

        poolTimer -= deltaTime;
        if (poolTimer <= 0f)
        {
            poolTimer += poolInterval;
            if (pools.Count >= maxPools) RemovePool(0);
            // Mostly near the player, so the ice is always a decision, not scenery.
            Vector2 at = essenceAfter + Random.insideUnitCircle * poolRadius * 1.6f;
            at.x = Mathf.Clamp(at.x, -halfW + poolRadius * 0.6f, halfW - poolRadius * 0.6f);
            at.y = Mathf.Clamp(at.y, -halfH + poolRadius * 0.6f, halfH - poolRadius * 0.6f);
            var pool = new Pool { Position = at, Radius = poolRadius };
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
            p.Radius = poolRadius + poolGrowth * p.Age;
            float grow = Mathf.Clamp01(p.Age / 0.7f);             // forming: harmless until it has frozen
            float fade = Mathf.Clamp01((poolLifetime - p.Age) / 0.6f);
            p.Picture.rectTransform.sizeDelta = Vector2.one * p.Radius * 2f;
            p.Picture.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.3f, 1f, grow);
            p.Picture.color = new Color(Ice.r, Ice.g, Ice.b, (grow < 1f ? 0.18f : 0.42f) * fade);
            if (grow >= 1f && (essenceAfter - p.Position).sqrMagnitude <= p.Radius * p.Radius) onIce = true;
        }
        owner.MoveSpeedScale = onIce ? slowFactor : 1f;

        icicleTimer -= deltaTime;
        if (icicleTimer <= 0f)
        {
            icicleTimer += icicleInterval * (finale ? finaleIntervalScale : 1f);
            var icicle = new Icicle
            {
                X = Mathf.Clamp(essenceAfter.x + Random.Range(-60f, 60f), -halfW + 12f, halfW - 12f),
                Y = halfH + 40f,
                LandY = Mathf.Clamp(essenceAfter.y + Random.Range(-70f, 70f), -halfH + 20f, halfH - 20f)
            };
            icicle.Stripe = DragonFx.Make(transform, "IcicleWarning", HazardFx.Square, 0f, new Color(IceLight.r, IceLight.g, IceLight.b, 0.2f));
            icicle.Stripe.rectTransform.sizeDelta = new Vector2(22f, arena.rect.height);
            icicle.Stripe.rectTransform.anchoredPosition = new Vector2(icicle.X, 0f);
            icicle.Mark = DragonFx.Make(transform, "IcicleLanding", HazardFx.ThinRing, 54f, new Color(IceLight.r, IceLight.g, IceLight.b, 0.7f));
            icicle.Mark.rectTransform.anchoredPosition = new Vector2(icicle.X, icicle.LandY);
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
                ic.Mark.rectTransform.localScale = Vector3.one * (1.3f - 0.3f * t);
                if (ic.Age >= icicleWarning) { ic.Falling = true; ic.Spike.enabled = true; }
                continue;
            }
            ic.Y -= icicleSpeed * deltaTime;
            ic.Spike.rectTransform.anchoredPosition = new Vector2(ic.X, ic.Y);
            ic.Stripe.color = new Color(IceLight.r, IceLight.g, IceLight.b, 0.1f);
            if (Mathf.Abs(essenceAfter.x - ic.X) < 7f + essenceRadius && Mathf.Abs(essenceAfter.y - ic.Y) < 23f + essenceRadius)
                owner.TryTakeHit();
            if (ic.Y <= ic.LandY)
            {
                Shatter(new Vector2(ic.X, ic.LandY));
                RemoveIcicle(i);
            }
        }

        float shardHit = 7f + essenceRadius;
        for (int i = shards.Count - 1; i >= 0; i--)
        {
            Shard s = shards[i];
            s.Age += deltaTime;
            if (s.Age >= shardLife) { Destroy(s.Picture.gameObject); shards.RemoveAt(i); continue; }
            s.Position += s.Velocity * deltaTime;
            s.Picture.rectTransform.anchoredPosition = s.Position;
            s.Picture.color = new Color(IceLight.r, IceLight.g, IceLight.b, Mathf.Clamp01((shardLife - s.Age) / 0.25f));
            if ((essenceAfter - s.Position).sqrMagnitude <= shardHit * shardHit) owner.TryTakeHit();
        }
    }

    // A burst of shards. If it lands in a pool the pool shatters as well: more shards, and the pool is gone.
    private void Shatter(Vector2 at)
    {
        int count = shardCount;
        for (int i = pools.Count - 1; i >= 0; i--)
        {
            if ((pools[i].Position - at).sqrMagnitude <= pools[i].Radius * pools[i].Radius)
            {
                count = Mathf.RoundToInt(shardCount * 1.75f);
                RemovePool(i);
                break;
            }
        }
        float offset = Random.value * Mathf.PI * 2f;
        for (int i = 0; i < count; i++)
        {
            float angle = offset + i * Mathf.PI * 2f / count;
            var shard = new Shard { Position = at, Velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * shardSpeed };
            shard.Picture = DragonFx.Make(transform, "IceShard", HazardFx.Square, 0f, IceLight);
            shard.Picture.rectTransform.sizeDelta = new Vector2(7f, 14f);
            shard.Picture.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg + 90f);
            shard.Picture.rectTransform.anchoredPosition = at;
            shards.Add(shard);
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
        if (ic.Mark != null) Destroy(ic.Mark.gameObject);
        icicles.RemoveAt(index);
    }

    public override void ClearProjectiles()
    {
        for (int i = pools.Count - 1; i >= 0; i--) RemovePool(i);
        for (int i = icicles.Count - 1; i >= 0; i--) RemoveIcicle(i);
        foreach (Shard s in shards) if (s.Picture != null) Destroy(s.Picture.gameObject);
        shards.Clear();
        if (owner != null) owner.MoveSpeedScale = 1f;
    }
}
