using UnityEngine;

public sealed class PathCannon : MonoBehaviour
{
    [SerializeField, Min(0.5f)] private float halfWidth = 3f;
    [SerializeField, Min(0f)] private float delay;
    private const float Cycle = 2.6f;
    private const float Warning = 0.65f;
    private const float Flight = 0.62f;
    private const float HitRadius = 0.42f;
    private const float CannonScale = 1.55f;
    private const float LaneOffset = 0.68f;
    private const float MuzzleInset = 0.6f * CannonScale;
    private static readonly Color Brass = new Color32(184, 135, 74, 255);
    private static readonly Color Flash = new Color32(255, 181, 70, 255);
    private static Sprite cannonSprite;
    private Player player;
    private BattleManager battle;
    private SpriteRenderer left, right, shot;
    private float elapsed;
    private bool fromLeft = true;
    private bool hit;

    public void Configure(float offset) => delay = offset;

    private void Start()
    {
        player = FindAnyObjectByType<Player>();
        battle = FindAnyObjectByType<BattleManager>();
        left = MakeCannon(-1);
        right = MakeCannon(1);
        shot = Piece("Cannonball", Vector2.zero, Vector2.one * 0.37f, Flash, 8);
        shot.enabled = false;
        elapsed = -delay;
    }

    private SpriteRenderer MakeCannon(int side)
    {
        float x = side * halfWidth;
        if (cannonSprite == null) cannonSprite = CreateCannonSprite();
        SpriteRenderer cannon = HazardFx.Make(transform, "Naval cannon", cannonSprite, Color.white, 5);
        cannon.flipX = side > 0;
        float lane = side * LaneOffset;
        cannon.transform.localPosition = new Vector2(x - side * 0.13f * CannonScale, lane - 0.09f * CannonScale);
        cannon.transform.localScale = Vector3.one * CannonScale;
        return Piece("Cannon fuse", new Vector2(x + side * 0.18f * CannonScale, lane + 0.21f * CannonScale),
            Vector2.one * 0.15f, Brass, 6);
    }

    private static Sprite CreateCannonSprite()
    {
        // Cast-iron barrel facing right, on a wooden naval carriage.
        string[] pixels =
        {
            ".................##.",
            ".#####.........##HH#",
            "#HHHHH####H#####HMI#",
            "#HIIIIIIIIHIIIIHHMI#",
            "#IIIIIIIIIIIIIIHHMI#",
            ".##################.",
            "...#WWW#####........",
            "..#WGGWWWWWW#.......",
            ".#GGWWWWGGWWW#......",
            ".#############......",
            "..#I#....#I#........",
            "...#......#........."
        };
        int width = pixels[0].Length;
        var texture = new Texture2D(width, pixels.Length, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave
        };
        for (int row = 0; row < pixels.Length; row++)
        for (int column = 0; column < width; column++)
        {
            Color color = pixels[row][column] switch
            {
                '#' => new Color32(26, 24, 31, 255),
                'H' => new Color32(126, 139, 147, 255),
                'I' => new Color32(66, 77, 86, 255),
                'M' => new Color32(38, 43, 50, 255),
                'W' => new Color32(114, 63, 41, 255),
                'G' => new Color32(177, 117, 68, 255),
                _ => Color.clear
            };
            texture.SetPixel(column, pixels.Length - 1 - row, color);
        }
        texture.Apply();
        var sprite = Sprite.Create(texture, new Rect(0, 0, width, pixels.Length), new Vector2(0.5f, 0.5f), 20f);
        sprite.hideFlags = HideFlags.HideAndDontSave;
        return sprite;
    }

    private SpriteRenderer Piece(string label, Vector2 position, Vector2 size, Color color, int order)
    {
        SpriteRenderer sprite = HazardFx.Make(transform, label, HazardFx.Square, color, order);
        sprite.transform.localPosition = position;
        sprite.transform.localScale = size;
        return sprite;
    }

    private void Update()
    {
        if (HazardFx.PlayerBusy(player, battle))
        {
            shot.enabled = false;
            left.color = right.color = Brass;
            return;
        }

        float previous = elapsed;
        elapsed += Time.deltaTime;
        left.color = right.color = Brass;
        shot.enabled = false;

        if (elapsed >= 0f && elapsed < Warning)
            (fromLeft ? left : right).color = Color.Lerp(Brass, Flash, Mathf.PingPong(elapsed * 8f, 1f));

        if (elapsed >= Warning && previous < Warning + Flight)
        {
            Vector2 start = BallPosition(previous);
            Vector2 end = BallPosition(elapsed);
            shot.transform.localPosition = end;
            shot.enabled = elapsed < Warning + Flight;
            Vector2 feet = transform.InverseTransformPoint(player.transform.position);
            float closestX = Mathf.Clamp(feet.x, Mathf.Min(start.x, end.x), Mathf.Max(start.x, end.x));
            if (!hit && (feet - new Vector2(closestX, end.y)).sqrMagnitude <= HitRadius * HitRadius)
            {
                hit = true;
                HazardFx.Hurt(player, 2, Flash);
            }
        }

        if (elapsed >= Cycle)
        {
            elapsed -= Cycle;
            fromLeft = !fromLeft;
            hit = false;
        }
    }

    private Vector2 BallPosition(float time)
    {
        float progress = Mathf.Clamp01((time - Warning) / Flight);
        float x = Mathf.Lerp(-halfWidth + MuzzleInset, halfWidth + 0.25f, progress);
        return fromLeft ? new Vector2(x, -LaneOffset) : new Vector2(-x, LaneOffset);
    }
}
