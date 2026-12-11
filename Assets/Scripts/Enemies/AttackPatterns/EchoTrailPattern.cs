using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Echo Acolyte attack: AFTERIMAGE. Mechanic: your own past comes back for you, and the echoes test your path.
/// 1) Violet echoes appear and then walk the exact path YOU walked a moment earlier, each running a different number
///    of seconds behind. Standing still is no defence, and doubling back over your own route leads them to you.
/// 2) Every few seconds a PATH PUZZLE: two walls of orbs sweep in from the right, each with three openings. Only
///    one opening is real: it glows. The other two look empty at first, but ghost orbs fade in and turn solid as
///    the wall nears. Pick the glowing opening (and the next wall's is somewhere else, so you have to swerve).
///    Touching a wall or a solid ghost is a heavy hit (several hits of damage at once).
/// </summary>
public sealed class EchoTrailPattern : EnemyAttackPattern
{
    [Header("Chasing echoes")]
    [SerializeField, Min(0.5f)] private float echoInterval = 1.3f;
    [SerializeField, Min(1f)] private float echoLifetime = 6f;
    [SerializeField, Min(0.2f)] private float fadeIn = 0.45f;
    [SerializeField, Min(4f)] private float echoRadius = 15f;
    [SerializeField, Range(1, 6)] private int maxEchoes = 4;
    [Tooltip("How many seconds behind the player each new echo runs (cycled).")]
    [SerializeField] private float[] delays = { 0.8f, 1.3f, 1.8f };

    [Header("Path puzzle")]
    [SerializeField, Min(0f)] private float puzzleStart = 2.2f;
    [SerializeField, Min(2f)] private float puzzleEvery = 5.6f;
    [SerializeField, Range(1, 4)] private int wallsPerRound = 2;
    [SerializeField, Min(0.5f)] private float wallSpacing = 1.4f;
    [SerializeField, Min(1f)] private float wallCrossTime = 3.2f;
    [SerializeField, Min(4f)] private float orbRadius = 11f;
    [SerializeField, Range(0.1f, 0.3f)] private float openingFraction = 0.2f;
    [Tooltip("How many hits' worth of damage a wrong turn costs.")]
    [SerializeField, Range(1, 6)] private int heavyMultiplier = 2;

    private struct Sample { public float Time; public Vector2 Position; }

    private sealed class Echo { public Image Picture, Glow; public float Age, Delay; }

    private sealed class Orb { public Image Picture; public float Y; }

    private sealed class Wall
    {
        public float X;
        public readonly List<Orb> Solid = new List<Orb>();
        public readonly List<Orb> Ghosts = new List<Orb>();   // fill the two false openings
        public Image Halo;                                    // lights the real opening
        public float TrueY;
        public bool GhostsSolid;
    }

    private readonly List<Sample> history = new List<Sample>();
    private readonly List<Echo> echoes = new List<Echo>();
    private readonly List<Wall> walls = new List<Wall>();
    private DodgePhaseController owner;
    private RectTransform arena;
    private float clock, spawnTimer, puzzleTimer, wallTimer;
    private int spawned, pendingWalls, lastTrueSlot;

    private static readonly Color Violet = new Color32(150, 110, 210, 255);
    private static readonly Color VioletLight = new Color32(222, 204, 252, 255);
    private static readonly Color VioletDark = new Color32(104, 70, 168, 255);

    public override void Initialize(DodgePhaseController controller, RectTransform arenaArea)
    {
        owner = controller;
        arena = arenaArea;
        clock = 0f;
        spawnTimer = 0.2f;
        puzzleTimer = puzzleStart;
        wallTimer = 0f;
        pendingWalls = 0;
        lastTrueSlot = -1;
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

        TickEchoes(deltaTime, essenceAfter, essenceRadius);
        TickPuzzle(deltaTime, essenceAfter, essenceRadius);

        // Keep only what the oldest echo can still need.
        float oldestNeeded = clock - 3f;
        while (history.Count > 2 && history[1].Time < oldestNeeded) history.RemoveAt(0);
    }

    // ------------------------------------------------------------------------------------------ chasing echoes

    private void TickEchoes(float deltaTime, Vector2 essenceAfter, float essenceRadius)
    {
        spawnTimer -= deltaTime;
        if (spawnTimer <= 0f && echoes.Count < maxEchoes)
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
    }

    // ------------------------------------------------------------------------------------------ path puzzle

    private void TickPuzzle(float deltaTime, Vector2 essenceAfter, float essenceRadius)
    {
        if (arena == null) return;
        float width = arena.rect.width, height = arena.rect.height;
        if (width <= 1f || height <= 1f) return;

        puzzleTimer -= deltaTime;
        if (puzzleTimer <= 0f && pendingWalls == 0)
        {
            puzzleTimer += puzzleEvery;
            pendingWalls = wallsPerRound;
            wallTimer = 0f;
        }
        wallTimer -= deltaTime;
        if (pendingWalls > 0 && wallTimer <= 0f)
        {
            SpawnWall(width, height);
            pendingWalls--;
            wallTimer = wallSpacing;
        }

        float speed = width / wallCrossTime;
        float hit = orbRadius + essenceRadius;
        for (int i = walls.Count - 1; i >= 0; i--)
        {
            Wall wall = walls[i];
            wall.X -= speed * deltaTime;
            if (wall.X < -width * 0.5f - orbRadius * 2f)
            {
                DestroyWall(wall);
                walls.RemoveAt(i);
                continue;
            }

            // The false openings fade from faint to solid between 35% and 20% of the way across the right half.
            float k = Mathf.InverseLerp(width * 0.35f, width * 0.2f, wall.X);
            wall.GhostsSolid = k >= 1f;
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 9f);
            if (wall.Halo != null)
            {
                wall.Halo.rectTransform.anchoredPosition = new Vector2(wall.X, wall.TrueY);
                wall.Halo.color = new Color(VioletLight.r, VioletLight.g, VioletLight.b, 0.22f + 0.2f * pulse);
            }
            foreach (Orb orb in wall.Solid) Place(orb, wall.X);
            foreach (Orb orb in wall.Ghosts)
            {
                Place(orb, wall.X);
                orb.Picture.color = new Color(VioletDark.r, VioletDark.g, VioletDark.b, Mathf.Lerp(0.18f, 1f, k));
            }

            if (Mathf.Abs(essenceAfter.x - wall.X) > hit) continue;
            if (Touches(wall.Solid, wall.X, essenceAfter, hit) || (wall.GhostsSolid && Touches(wall.Ghosts, wall.X, essenceAfter, hit)))
                owner.TryTakeHit(heavyMultiplier);
        }
    }

    private static void Place(Orb orb, float x)
    {
        orb.Picture.rectTransform.anchoredPosition = new Vector2(x, orb.Y);
    }

    private static bool Touches(List<Orb> orbs, float x, Vector2 point, float reach)
    {
        float reachSquared = reach * reach;
        foreach (Orb orb in orbs)
        {
            float dx = point.x - x, dy = point.y - orb.Y;
            if (dx * dx + dy * dy <= reachSquared) return true;
        }
        return false;
    }

    private void SpawnWall(float width, float height)
    {
        // Three openings (low, middle, high); the real one is never the same slot twice in a row, so you swerve.
        int trueSlot;
        do { trueSlot = Random.Range(0, 3); } while (trueSlot == lastTrueSlot);
        lastTrueSlot = trueSlot;

        float openingHalf = height * openingFraction * 0.5f;
        float[] slots = { -height * 0.3f, 0f, height * 0.3f };
        var wall = new Wall { X = width * 0.5f - orbRadius, TrueY = slots[trueSlot] };

        float step = orbRadius * 1.7f;
        for (float y = -height * 0.5f + orbRadius; y <= height * 0.5f - orbRadius + 0.01f; y += step)
        {
            int slot = -1;
            for (int s = 0; s < 3; s++) if (Mathf.Abs(y - slots[s]) < openingHalf) slot = s;
            if (slot == trueSlot) continue;
            var orb = new Orb { Y = y, Picture = DragonFx.Make(transform, "EchoWallOrb", DragonFx.Disc, orbRadius * 2f, slot < 0 ? VioletLight : VioletDark) };
            (slot < 0 ? wall.Solid : wall.Ghosts).Add(orb);
        }
        wall.Halo = DragonFx.Make(transform, "EchoRealGap", DragonFx.Disc, openingHalf * 2f, new Color(VioletLight.r, VioletLight.g, VioletLight.b, 0.3f));
        walls.Add(wall);
    }

    private static void DestroyWall(Wall wall)
    {
        foreach (Orb orb in wall.Solid) if (orb.Picture != null) Destroy(orb.Picture.gameObject);
        foreach (Orb orb in wall.Ghosts) if (orb.Picture != null) Destroy(orb.Picture.gameObject);
        if (wall.Halo != null) Destroy(wall.Halo.gameObject);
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
        foreach (Wall wall in walls) DestroyWall(wall);
        walls.Clear();
    }
}
