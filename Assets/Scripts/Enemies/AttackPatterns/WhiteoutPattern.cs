using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Frost Acolyte attack 3: WHITEOUT. Mechanic: a blizzard. Snow thickens over the arena while walls of ice sweep
/// across it, each with a single gap. Slow pools freeze right in front of the next gap, so lining up for it costs time.
/// A wall that you touch outside its gap is a heavy hit. The last seconds are faster, closer-together walls.
/// </summary>
public sealed class WhiteoutPattern : EnemyAttackPattern
{
    [SerializeField, Min(0.8f)] private float wallEvery = 2.7f;
    [SerializeField, Min(1f)] private float wallCrossTime = 3.1f;
    [SerializeField, Min(40f)] private float gapSize = 116f;
    [SerializeField, Min(10f)] private float pieceSpacing = 30f;
    [SerializeField, Min(4f)] private float pieceHalf = 14f;
    [SerializeField, Min(40f)] private float poolRadius = 80f;
    [SerializeField, Range(0.1f, 1f)] private float slowFactor = 0.4f;
    [SerializeField, Min(1f)] private float finaleStart = 13.5f;
    [SerializeField, Range(0.3f, 1f)] private float finaleScale = 0.62f;
    [SerializeField, Range(1, 3)] private int heavyMultiplier = 2;

    private sealed class Wall { public List<Image> Pieces = new List<Image>(); public float X, Direction, GapY, Speed; public Image Marker; }
    private sealed class Flake { public Image Picture; public Vector2 Position; public float Speed; }
    private sealed class Pool { public Image Picture; public Vector2 Position; public float Age; }

    private readonly List<Wall> walls = new List<Wall>();
    private readonly List<Flake> flakes = new List<Flake>();
    private readonly List<Pool> pools = new List<Pool>();
    private DodgePhaseController owner;
    private RectTransform arena;
    private Image veil;
    private float elapsed, wallTimer, lastGapY;
    private bool fromRight = true;

    private static readonly Color Ice = new Color32(110, 175, 236, 255);
    private static readonly Color IceLight = new Color32(214, 240, 255, 255);
    private static readonly Color IceDark = new Color32(70, 120, 190, 255);

    public override void Initialize(DodgePhaseController controller, RectTransform arenaArea)
    {
        owner = controller;
        arena = arenaArea;
        elapsed = 0f;
        wallTimer = 1.0f;
        lastGapY = 0f;
        fromRight = Random.value < 0.5f;
        ClearProjectiles();
        float halfW = arena.rect.width * 0.5f, halfH = arena.rect.height * 0.5f;
        veil = DragonFx.Make(transform, "SnowVeil", HazardFx.Square, 0f, new Color(IceLight.r, IceLight.g, IceLight.b, 0f));
        veil.rectTransform.sizeDelta = arena.rect.size + new Vector2(40f, 40f);
        for (int i = 0; i < 46; i++)
        {
            var flake = new Flake { Position = new Vector2(Random.Range(-halfW, halfW), Random.Range(-halfH, halfH)), Speed = Random.Range(120f, 260f) };
            flake.Picture = DragonFx.Make(transform, "Snowflake", HazardFx.Square, 0f, new Color(1f, 1f, 1f, 0.55f));
            flake.Picture.rectTransform.sizeDelta = Vector2.one * Random.Range(3f, 6f);
            flakes.Add(flake);
        }
    }

    public override void Tick(float deltaTime, Vector2 essenceBefore, Vector2 essenceAfter, float essenceRadius)
    {
        if (owner == null || arena == null || deltaTime <= 0f) return;
        float halfW = arena.rect.width * 0.5f, halfH = arena.rect.height * 0.5f;
        elapsed += deltaTime;
        bool finale = elapsed >= finaleStart;

        // The snow thickens as the attack goes on.
        float thick = Mathf.Clamp01(elapsed / 10f);
        veil.color = new Color(IceLight.r, IceLight.g, IceLight.b, 0.06f + 0.17f * thick);
        foreach (Flake f in flakes)
        {
            f.Position += new Vector2(-f.Speed * 1.3f, -f.Speed * 0.55f) * deltaTime;
            if (f.Position.x < -halfW - 10f) f.Position.x = halfW + 10f;
            if (f.Position.y < -halfH - 10f) f.Position.y = halfH + 10f;
            f.Picture.rectTransform.anchoredPosition = f.Position;
        }

        wallTimer -= deltaTime;
        if (wallTimer <= 0f)
        {
            wallTimer += wallEvery * (finale ? finaleScale : 1f);
            SpawnWall(halfW, halfH, finale);
        }

        bool onIce = false;
        for (int i = pools.Count - 1; i >= 0; i--)
        {
            Pool p = pools[i];
            p.Age += deltaTime;
            if (p.Age >= 5f) { Destroy(p.Picture.gameObject); pools.RemoveAt(i); continue; }
            float grow = Mathf.Clamp01(p.Age / 0.6f);
            float fade = Mathf.Clamp01((5f - p.Age) / 0.6f);
            p.Picture.color = new Color(Ice.r, Ice.g, Ice.b, (grow < 1f ? 0.15f : 0.4f) * fade);
            if (grow >= 1f && (essenceAfter - p.Position).sqrMagnitude <= poolRadius * poolRadius) onIce = true;
        }
        owner.MoveSpeedScale = onIce ? slowFactor : 1f;

        for (int i = walls.Count - 1; i >= 0; i--)
        {
            Wall w = walls[i];
            w.X += w.Direction * w.Speed * deltaTime;
            foreach (Image piece in w.Pieces) { Vector2 pos = piece.rectTransform.anchoredPosition; pos.x = w.X; piece.rectTransform.anchoredPosition = pos; }
            w.Marker.rectTransform.anchoredPosition = new Vector2(w.X, w.GapY);
            if (Mathf.Abs(w.X) > halfW + 60f && Mathf.Sign(w.X) == Mathf.Sign(w.Direction)) { RemoveWall(i); continue; }
            // Touching the wall anywhere but fully inside the gap is a heavy hit.
            if (Mathf.Abs(essenceAfter.x - w.X) < pieceHalf + essenceRadius && Mathf.Abs(essenceAfter.y - w.GapY) > gapSize * 0.5f - essenceRadius)
                owner.TryTakeHit(heavyMultiplier);
        }
    }

    private void SpawnWall(float halfW, float halfH, bool finale)
    {
        var wall = new Wall
        {
            Direction = fromRight ? -1f : 1f,
            X = fromRight ? halfW + pieceHalf * 2f : -halfW - pieceHalf * 2f,
            Speed = (halfW * 2f + pieceHalf * 4f) / (wallCrossTime * (finale ? 0.8f : 1f))
        };
        // The gap is always reachable from the last one.
        float gapMin = -halfH + gapSize * 0.5f + 8f, gapMax = halfH - gapSize * 0.5f - 8f;
        wall.GapY = Mathf.Clamp(lastGapY + Random.Range(-220f, 220f), gapMin, gapMax);
        lastGapY = wall.GapY;
        for (float y = -halfH - pieceSpacing; y <= halfH + pieceSpacing; y += pieceSpacing)
        {
            if (Mathf.Abs(y - wall.GapY) < gapSize * 0.5f) continue;
            Image piece = DragonFx.Make(transform, "IceWall", HazardFx.Square, 0f, Mathf.Abs(y - wall.GapY) < gapSize * 0.5f + pieceSpacing ? IceLight : IceDark);
            piece.rectTransform.sizeDelta = new Vector2(pieceHalf * 2f, pieceSpacing + 2f);
            piece.rectTransform.anchoredPosition = new Vector2(wall.X, y);
            wall.Pieces.Add(piece);
        }
        // A faint ring floating in the gap, so it can be found through the snow.
        wall.Marker = DragonFx.Make(transform, "WallGap", HazardFx.ThinRing, gapSize * 0.7f, new Color(IceLight.r, IceLight.g, IceLight.b, 0.55f));
        walls.Add(wall);

        // Ice in front of the gap: lining up for it costs time.
        float poolX = fromRight ? Random.Range(40f, halfW * 0.55f) : Random.Range(-halfW * 0.55f, -40f);
        var pool = new Pool { Position = new Vector2(poolX, Mathf.Clamp(wall.GapY + Random.Range(-60f, 60f), -halfH + 40f, halfH - 40f)) };
        pool.Picture = DragonFx.Make(transform, "FrostPool", DragonFx.Disc, poolRadius * 2f, new Color(Ice.r, Ice.g, Ice.b, 0f));
        pool.Picture.rectTransform.anchoredPosition = pool.Position;
        pools.Add(pool);
        fromRight = !fromRight;
    }

    private void RemoveWall(int index)
    {
        Wall w = walls[index];
        foreach (Image piece in w.Pieces) if (piece != null) Destroy(piece.gameObject);
        if (w.Marker != null) Destroy(w.Marker.gameObject);
        walls.RemoveAt(index);
    }

    public override void ClearProjectiles()
    {
        for (int i = walls.Count - 1; i >= 0; i--) RemoveWall(i);
        foreach (Flake f in flakes) if (f.Picture != null) Destroy(f.Picture.gameObject);
        flakes.Clear();
        foreach (Pool p in pools) if (p.Picture != null) Destroy(p.Picture.gameObject);
        pools.Clear();
        if (veil != null) Destroy(veil.gameObject);
        veil = null;
        if (owner != null) owner.MoveSpeedScale = 1f;
    }
}
