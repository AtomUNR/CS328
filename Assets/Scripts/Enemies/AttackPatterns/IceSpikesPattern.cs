using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Frost Acolyte attack 4: ICE SPIKES. Mechanic: lanes. The arena is split into horizontal lanes; every volley some
/// of them are marked (a flashing band), then spikes erupt along the marked lanes. A slow pool freezes in one of the
/// safe lanes, so staying out of danger means committing to a lane early. The finale marks four of the five.
/// </summary>
public sealed class IceSpikesPattern : EnemyAttackPattern
{
    [SerializeField, Range(3, 7)] private int laneCount = 5;
    [SerializeField, Range(1, 6)] private int dangerLanes = 3;
    [SerializeField, Min(0.5f)] private float volleyEvery = 2.5f;
    [SerializeField, Min(0.3f)] private float warning = 0.95f;
    [SerializeField, Min(0.1f)] private float erupt = 0.45f;
    [SerializeField, Min(20f)] private float poolRadius = 78f;
    [SerializeField, Range(0.1f, 1f)] private float slowFactor = 0.36f;
    [SerializeField, Min(1f)] private float finaleStart = 12.5f;
    [SerializeField, Min(0.3f)] private float finaleWarning = 0.7f;

    private sealed class Volley
    {
        public readonly List<int> Lanes = new List<int>();
        public readonly List<Image> Bands = new List<Image>();
        public readonly List<Image> Spikes = new List<Image>();
        public float Age, Warning;
    }

    private sealed class Pool { public Image Picture; public Vector2 Position; public float Age; }

    private readonly List<Volley> volleys = new List<Volley>();
    private readonly List<Pool> pools = new List<Pool>();
    private DodgePhaseController owner;
    private RectTransform arena;
    private float elapsed, volleyTimer;

    private static readonly Color Ice = new Color32(110, 175, 236, 255);
    private static readonly Color IceLight = new Color32(214, 240, 255, 255);
    private static readonly Color IceDark = new Color32(70, 120, 190, 255);

    public override void Initialize(DodgePhaseController controller, RectTransform arenaArea)
    {
        owner = controller;
        arena = arenaArea;
        elapsed = 0f;
        volleyTimer = 0.8f;
        ClearProjectiles();
    }

    public override void Tick(float deltaTime, Vector2 essenceBefore, Vector2 essenceAfter, float essenceRadius)
    {
        if (owner == null || arena == null || deltaTime <= 0f) return;
        float halfW = arena.rect.width * 0.5f, halfH = arena.rect.height * 0.5f;
        float laneHeight = arena.rect.height / laneCount;
        elapsed += deltaTime;
        bool finale = elapsed >= finaleStart;

        volleyTimer -= deltaTime;
        if (volleyTimer <= 0f)
        {
            volleyTimer += volleyEvery * (finale ? 0.8f : 1f);
            StartVolley(halfW, halfH, laneHeight, finale);
        }

        bool onIce = false;
        for (int i = pools.Count - 1; i >= 0; i--)
        {
            Pool p = pools[i];
            p.Age += deltaTime;
            if (p.Age >= 4.5f) { Destroy(p.Picture.gameObject); pools.RemoveAt(i); continue; }
            float grow = Mathf.Clamp01(p.Age / 0.5f);
            float fade = Mathf.Clamp01((4.5f - p.Age) / 0.5f);
            p.Picture.color = new Color(Ice.r, Ice.g, Ice.b, (grow < 1f ? 0.15f : 0.42f) * fade);
            if (grow >= 1f && (essenceAfter - p.Position).sqrMagnitude <= poolRadius * poolRadius) onIce = true;
        }
        owner.MoveSpeedScale = onIce ? slowFactor : 1f;

        for (int i = volleys.Count - 1; i >= 0; i--)
        {
            Volley v = volleys[i];
            v.Age += deltaTime;
            bool erupting = v.Age >= v.Warning && v.Age < v.Warning + erupt;
            float rise = Mathf.Clamp01((v.Age - v.Warning) / 0.12f);       // spikes shoot up fast
            float fall = Mathf.Clamp01((v.Warning + erupt + 0.2f - v.Age) / 0.2f);
            for (int k = 0; k < v.Lanes.Count; k++)
            {
                float centre = LaneCentre(v.Lanes[k], halfH, laneHeight);
                if (v.Age < v.Warning)
                {
                    float flash = Mathf.Sin(v.Age * 18f) > 0f ? 0.34f : 0.14f;
                    float t = v.Age / v.Warning;
                    v.Bands[k].color = new Color(IceLight.r, IceLight.g, IceLight.b, Mathf.Lerp(0.1f, flash, t));
                }
                else
                {
                    v.Bands[k].color = new Color(IceLight.r, IceLight.g, IceLight.b, 0.1f * fall);
                }
                if (erupting && Mathf.Abs(essenceAfter.y - centre) < laneHeight * 0.5f + essenceRadius * 0.6f) owner.TryTakeHit();
            }
            foreach (Image spike in v.Spikes)
            {
                Vector2 size = spike.rectTransform.sizeDelta;
                size.y = laneHeight * 0.95f * rise * fall;
                spike.rectTransform.sizeDelta = size;
                spike.enabled = v.Age >= v.Warning && fall > 0f;
            }
            if (v.Age >= v.Warning + erupt + 0.25f) RemoveVolley(i);
        }
    }

    private float LaneCentre(int lane, float halfH, float laneHeight) { return -halfH + laneHeight * (lane + 0.5f); }

    private void StartVolley(float halfW, float halfH, float laneHeight, bool finale)
    {
        var v = new Volley { Warning = finale ? finaleWarning : warning };
        int danger = finale ? laneCount - 1 : dangerLanes;
        var all = new List<int>();
        for (int i = 0; i < laneCount; i++) all.Add(i);
        // Shuffle, then the first `danger` lanes are the marked ones.
        for (int i = all.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); int tmp = all[i]; all[i] = all[j]; all[j] = tmp; }
        for (int i = 0; i < danger; i++) v.Lanes.Add(all[i]);
        for (int i = 0; i < v.Lanes.Count; i++)
        {
            float centre = LaneCentre(v.Lanes[i], halfH, laneHeight);
            Image band = DragonFx.Make(transform, "SpikeLane", HazardFx.Square, 0f, new Color(IceLight.r, IceLight.g, IceLight.b, 0.1f));
            band.rectTransform.sizeDelta = new Vector2(arena.rect.width + 40f, laneHeight - 4f);
            band.rectTransform.anchoredPosition = new Vector2(0f, centre);
            v.Bands.Add(band);
            for (float x = -halfW + 24f; x < halfW; x += 54f)
            {
                Image spike = DragonFx.Make(transform, "IceSpike", HazardFx.Square, 0f, IceLight);
                spike.rectTransform.sizeDelta = new Vector2(26f, 1f);
                spike.rectTransform.anchoredPosition = new Vector2(x, centre);
                spike.rectTransform.localRotation = Quaternion.identity;
                spike.enabled = false;
                v.Spikes.Add(spike);
            }
        }
        volleys.Add(v);

        // Ice in one of the safe lanes (but never both of two, so there is always a clean way through).
        var safe = new List<int>();
        for (int i = danger; i < all.Count; i++) safe.Add(all[i]);
        if (safe.Count >= 2)
        {
            int lane = safe[Random.Range(0, safe.Count)];
            var pool = new Pool { Position = new Vector2(Random.Range(-halfW * 0.7f, halfW * 0.7f), LaneCentre(lane, halfH, laneHeight)) };
            pool.Picture = DragonFx.Make(transform, "FrostPool", DragonFx.Disc, poolRadius * 2f, new Color(Ice.r, Ice.g, Ice.b, 0f));
            pool.Picture.rectTransform.anchoredPosition = pool.Position;
            pools.Add(pool);
        }
    }

    private void RemoveVolley(int index)
    {
        Volley v = volleys[index];
        foreach (Image b in v.Bands) if (b != null) Destroy(b.gameObject);
        foreach (Image s in v.Spikes) if (s != null) Destroy(s.gameObject);
        volleys.RemoveAt(index);
    }

    public override void ClearProjectiles()
    {
        for (int i = volleys.Count - 1; i >= 0; i--) RemoveVolley(i);
        foreach (Pool p in pools) if (p.Picture != null) Destroy(p.Picture.gameObject);
        pools.Clear();
        if (owner != null) owner.MoveSpeedScale = 1f;
    }
}
