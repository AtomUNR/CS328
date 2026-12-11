using System.Collections.Generic;
using UnityEngine;

public sealed class PathCannon : MonoBehaviour
{
    [SerializeField, Min(0.5f)] private float halfWidth = 3f;
    [SerializeField, Min(0f)] private float delay;
    private const float Cycle = 2.6f;
    private const float Warning = 0.65f;
    private const float Flight = 0.62f;
    private const float BallRadius = 0.185f;
    private const float ImpactTime = 0.19f;
    private const float CannonScale = 1.55f;
    private const float LaneOffset = 0.68f;
    private const float MuzzleInset = 0.6f * CannonScale;
    private static readonly Color Brass = new Color32(184, 135, 74, 255);
    private static readonly Color Flash = new Color32(255, 181, 70, 255);
    private static Sprite cannonSprite;
    private Player player;
    private CapsuleCollider2D playerBody;
    private BattleManager battle;
    private SpriteRenderer left, right, shot, impact;
    private readonly List<RaycastHit2D> contacts = new();
    private ContactFilter2D playerFilter;
    private float elapsed;
    private float impactRemaining;
    private bool fromLeft = true;
    private bool hit;

    public void Configure(float offset) => delay = offset;

    private void Start()
    {
        player = FindAnyObjectByType<Player>();
        if (player != null && player.TryGetComponent(out playerBody))
            playerFilter.SetLayerMask(1 << playerBody.gameObject.layer);
        battle = FindAnyObjectByType<BattleManager>();
        left = MakeCannon(-1);
        right = MakeCannon(1);
        shot = Piece("Cannonball", Vector2.zero, Vector2.one * (BallRadius * 2f), Flash, 8);
        impact = HazardFx.Make(transform, "Cannonball impact", HazardFx.Ring, Flash, 240);
        shot.enabled = false;
        impact.enabled = false;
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
        if (impactRemaining > 0f)
        {
            impactRemaining -= Time.deltaTime;
            float progress = 1f - Mathf.Clamp01(impactRemaining / ImpactTime);
            impact.transform.localScale = Vector3.one * Mathf.Lerp(0.35f, 1.1f, progress);
            impact.color = new Color(Flash.r, Flash.g, Flash.b, 1f - progress);
            impact.enabled = impactRemaining > 0f;
        }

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

        if (!hit && elapsed >= Warning && previous < Warning + Flight)
        {
            Vector2 start = BallPosition(previous);
            Vector2 end = BallPosition(elapsed);
            shot.transform.localPosition = end;
            shot.enabled = elapsed < Warning + Flight;
            CheckImpact(transform.TransformPoint(start), transform.TransformPoint(end));
        }

        if (elapsed >= Cycle)
        {
            elapsed -= Cycle;
            fromLeft = !fromLeft;
            hit = false;
        }
    }

    private void CheckImpact(Vector2 start, Vector2 end)
    {
        if (playerBody == null) return;

        Vector2 travel = end - start;
        Physics2D.CircleCast(start, BallRadius, travel.normalized, playerFilter, contacts, travel.magnitude);
        foreach (RaycastHit2D contact in contacts)
        {
            if (contact.collider != playerBody) continue;

            hit = true;
            shot.enabled = false;
            impact.transform.position = contact.point;
            impact.transform.localScale = Vector3.one * 0.35f;
            impact.color = Flash;
            impact.enabled = true;
            impactRemaining = ImpactTime;
            HazardFx.Hurt(player, 2, Flash);
            return;
        }
    }

    private Vector2 BallPosition(float time)
    {
        float progress = Mathf.Clamp01((time - Warning) / Flight);
        float x = Mathf.Lerp(-halfWidth + MuzzleInset, halfWidth + 0.25f, progress);
        return fromLeft ? new Vector2(x, -LaneOffset) : new Vector2(-x, LaneOffset);
    }
}
