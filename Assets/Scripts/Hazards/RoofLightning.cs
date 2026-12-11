using UnityEngine;

public sealed class RoofLightning : MonoBehaviour
{
    private const float WarningTime = 0.85f;
    private const float FlashTime = 0.18f;
    private static readonly Color IceBlue = new Color32(140, 211, 255, 255);
    private static readonly Color WarningOrange = new Color32(255, 111, 40, 255);
    private static readonly Color WarningGold = new Color32(255, 227, 77, 255);
    private static Sprite boltSprite;
    private Player player;
    private Collider2D playerBody;
    private BattleManager battle;
    private SpriteRenderer marker, bolt;
    private Vector2 impact;
    private float timeLeft;
    private enum Phase { Rest, Warning, Strike }
    private Phase phase;

    private void Start()
    {
        player = FindAnyObjectByType<Player>();
        if (player != null) playerBody = player.GetComponent<CapsuleCollider2D>();
        battle = FindAnyObjectByType<BattleManager>();

        if (boltSprite == null) boltSprite = CreateBolt();
        marker = HazardFx.Make(transform, "Strike mark", HazardFx.Ring, WarningOrange, -22);
        marker.transform.localScale = Vector3.one * 0.8f;
        SpriteRenderer center = HazardFx.Make(marker.transform, "Impact point", HazardFx.Square, WarningGold, -21);
        center.transform.localScale = Vector3.one * 0.16f;
        bolt = HazardFx.Make(transform, "Lightning bolt", boltSprite, Color.white, 240);
        Rest();
    }

    private void Update()
    {
        bool inUpperRoof = player != null && player.transform.position.y > 0.8f;
        if (!inUpperRoof || HazardFx.PlayerBusy(player, battle))
        {
            if (phase != Phase.Rest) Rest();
            return;
        }

        timeLeft -= Time.deltaTime;
        switch (phase)
        {
            case Phase.Rest:
                if (timeLeft <= 0f) MarkImpact();
                break;
            case Phase.Warning:
                marker.color = Color.Lerp(WarningOrange, WarningGold, Mathf.PingPong(timeLeft * 6f, 1f));
                if (timeLeft <= 0f) Strike();
                break;
            case Phase.Strike:
                if (timeLeft <= 0f) Rest();
                break;
        }
    }

    private void MarkImpact()
    {
        Vector2 center = player.transform.position;
        // Draw once from the nearby walkable roof. The mark stays fixed as the player moves.
        impact = new Vector2(Random.Range(Mathf.Clamp(center.x - 2f, -4.6f, 3.6f),
                                          Mathf.Clamp(center.x + 2f, -3.6f, 4.6f)),
                             Random.Range(Mathf.Clamp(center.y - 1.5f, 0.85f, 4.2f),
                                          Mathf.Clamp(center.y + 1.5f, 1.85f, 5.2f)));
        marker.transform.position = impact;
        bolt.transform.position = impact;
        marker.color = WarningOrange;
        marker.gameObject.SetActive(true);
        phase = Phase.Warning;
        timeLeft = WarningTime;
    }

    private void Strike()
    {
        phase = Phase.Strike;
        timeLeft = FlashTime;
        marker.gameObject.SetActive(false);
        bolt.enabled = true;

        // Damage is evaluated once, at the bolt tip. The warning ring and the visible
        // upper part of the bolt do not contribute to the hit.
        if (playerBody != null && playerBody.OverlapPoint(impact))
            HazardFx.Hurt(player, 2, IceBlue);
    }

    private void Rest()
    {
        phase = Phase.Rest;
        timeLeft = Random.Range(0.8f, 1.65f);
        marker.gameObject.SetActive(false);
        bolt.enabled = false;
    }

    private static Sprite CreateBolt()
    {
        const int width = 32, height = 112;
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave
        };
        texture.SetPixels32(new Color32[width * height]);
        Vector2Int[] spine = { new(16, 0), new(22, 23), new(12, 43), new(20, 57), new(9, 79), new(18, 111) };
        for (int i = 1; i < spine.Length; i++)
            DrawSegment(texture, spine[i - 1], spine[i], 2);
        DrawSegment(texture, spine[2], new Vector2Int(2, 29), 1);
        DrawSegment(texture, spine[4], new Vector2Int(28, 92), 1);
        texture.Apply();
        var sprite = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0f), 19f);
        sprite.hideFlags = HideFlags.HideAndDontSave;
        return sprite;
    }

    private static void DrawSegment(Texture2D texture, Vector2Int a, Vector2Int b, int halfWidth)
    {
        int steps = Mathf.Max(Mathf.Abs(b.x - a.x), Mathf.Abs(b.y - a.y));
        for (int step = 0; step <= steps; step++)
        {
            float t = (float)step / steps;
            int x = Mathf.RoundToInt(Mathf.Lerp(a.x, b.x, t));
            int y = Mathf.RoundToInt(Mathf.Lerp(a.y, b.y, t));
            for (int offset = -halfWidth; offset <= halfWidth; offset++)
                texture.SetPixel(x + offset, y, offset == 0 ? Color.white : IceBlue);
        }
    }
}
