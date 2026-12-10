using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Echo Acolyte attack: AFTERIMAGE. Mechanic: your own past comes back for you.
/// Violet echoes appear and then walk the exact path YOU walked a moment earlier, each running a different number
/// of seconds behind. Standing still is no defence (they arrive at your spot), and doubling back over your own
/// route leads them straight to you.
/// </summary>
public sealed class EchoTrailPattern : EnemyAttackPattern
{
    [SerializeField, Min(0.5f)] private float echoInterval = 1.7f;
    [SerializeField, Min(1f)] private float echoLifetime = 5.2f;
    [SerializeField, Min(0.2f)] private float fadeIn = 0.6f;
    [SerializeField, Min(4f)] private float echoRadius = 15f;
    [Tooltip("How many seconds behind the player each new echo runs (cycled).")]
    [SerializeField] private float[] delays = { 0.9f, 1.5f, 2.1f };

    private struct Sample { public float Time; public Vector2 Position; }

    private sealed class Echo { public Image Picture, Glow; public float Age, Delay; }

    private readonly List<Sample> history = new List<Sample>();
    private readonly List<Echo> echoes = new List<Echo>();
    private DodgePhaseController owner;
    private float clock, spawnTimer;
    private int spawned;

    private static readonly Color Violet = new Color32(150, 110, 210, 255);
    private static readonly Color VioletLight = new Color32(222, 204, 252, 255);

    public override void Initialize(DodgePhaseController controller, RectTransform arenaArea)
    {
        owner = controller;
        clock = 0f;
        spawnTimer = 0.2f;
        spawned = 0;
        history.Clear();
        ClearProjectiles();
    }

    public override void Tick(float deltaTime, Vector2 essenceBefore, Vector2 essenceAfter, float essenceRadius)
    {
        if (owner == null || deltaTime <= 0f) return;
        clock += deltaTime;
        if (history.Count == 0) history.Add(new Sample { Time = clock - deltaTime, Position = essenceBefore });
        history.Add(new Sample { Time = clock, Position = essenceAfter });

        spawnTimer -= deltaTime;
        if (spawnTimer <= 0f && echoes.Count < 3)
        {
            spawnTimer += echoInterval;
            float delay = delays[spawned % delays.Length];
            spawned++;
            var echo = new Echo { Delay = delay };
            echo.Glow = DragonFx.Make(transform, "EchoGlow", DragonFx.Disc, echoRadius * 3f, new Color(Violet.r, Violet.g, Violet.b, 0.18f));
            echo.Picture = DragonFx.Make(transform, "Echo", DragonFx.Disc, echoRadius * 2f, VioletLight);
            echoes.Add(echo);
        }

        float hit = echoRadius + essenceRadius;
        for (int i = echoes.Count - 1; i >= 0; i--)
        {
            Echo e = echoes[i];
            e.Age += deltaTime;
            if (e.Age >= echoLifetime)
            {
                Destroy(e.Glow.gameObject);
                Destroy(e.Picture.gameObject);
                echoes.RemoveAt(i);
                continue;
            }
            Vector2 position = Sample_At(clock - e.Delay);
            e.Picture.rectTransform.anchoredPosition = position;
            e.Glow.rectTransform.anchoredPosition = position;
            bool solid = e.Age >= fadeIn;
            float pulse = 0.85f + 0.15f * Mathf.Sin(Time.time * 14f);
            e.Picture.color = new Color(VioletLight.r, VioletLight.g, VioletLight.b, solid ? pulse : e.Age / fadeIn * 0.4f);
            e.Glow.color = new Color(Violet.r, Violet.g, Violet.b, solid ? 0.3f : 0.1f);
            // Fade out over the last second so its end is readable.
            float left = echoLifetime - e.Age;
            if (left < 1f) e.Picture.color *= new Color(1f, 1f, 1f, left);
            if (solid && left > 0.05f && (essenceAfter - position).sqrMagnitude <= hit * hit) owner.TryTakeHit();
        }

        // Keep only what the oldest echo can still need.
        float oldestNeeded = clock - 3f;
        while (history.Count > 2 && history[1].Time < oldestNeeded) history.RemoveAt(0);
    }

    // Where the player was at the given time (the history is in time order).
    private Vector2 Sample_At(float time)
    {
        if (history.Count == 0) return Vector2.zero;
        if (time <= history[0].Time) return history[0].Position;
        for (int i = history.Count - 1; i > 0; i--)
        {
            if (history[i - 1].Time > time) continue;
            Sample a = history[i - 1], b = history[i];
            float span = b.Time - a.Time;
            return span <= 0f ? b.Position : Vector2.Lerp(a.Position, b.Position, (time - a.Time) / span);
        }
        return history[0].Position;
    }

    public override void ClearProjectiles()
    {
        foreach (Echo e in echoes)
        {
            if (e.Glow != null) Destroy(e.Glow.gameObject);
            if (e.Picture != null) Destroy(e.Picture.gameObject);
        }
        echoes.Clear();
    }
}
