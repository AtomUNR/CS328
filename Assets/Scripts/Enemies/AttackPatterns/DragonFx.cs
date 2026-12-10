using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Small pixel-art pictures the dragon's attacks draw for themselves (no image files needed), in the same palette
/// as the dragon: black outline, orange, yellow and cream.
/// </summary>
public static class DragonFx
{
    private static readonly Color Outline = new Color32(12, 12, 17, 255);
    private static readonly Color Red = new Color32(214, 60, 30, 255);
    private static readonly Color Orange = new Color32(255, 140, 30, 255);
    private static readonly Color Yellow = new Color32(255, 214, 70, 255);
    private static readonly Color Cream = new Color32(255, 246, 214, 255);

    private static Sprite fireball, ring, disc;

    /// <summary>A round pixel-art fireball: outline, orange, yellow and a bright core.</summary>
    public static Sprite Fireball
    {
        get
        {
            if (fireball == null)
                fireball = Draw(16, (d, a) => d > 7.5f ? Clear : d > 6.3f ? Outline : d > 4.6f ? Orange : d > 2.6f ? Yellow : Cream);
            return fireball;
        }
    }

    /// <summary>A thin ring, for marking where something is about to land.</summary>
    public static Sprite Ring
    {
        get
        {
            if (ring == null)
                ring = Draw(64, (d, a) => d > 31.5f ? Clear : d > 29.5f ? Outline : d > 26f ? Orange : d > 24f ? Outline : Clear);
            return ring;
        }
    }

    /// <summary>A plain white disc to tint (the filling-up warning and the blast).</summary>
    public static Sprite Disc
    {
        get
        {
            if (disc == null)
                disc = Draw(64, (d, a) => d > 31.5f ? Clear : Color.white);
            return disc;
        }
    }

    private static readonly Color Clear = new Color(0f, 0f, 0f, 0f);

    private static Sprite Draw(int size, System.Func<float, float, Color> shade)
    {
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave
        };
        float c = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x - c, dy = y - c;
                texture.SetPixel(x, y, shade(Mathf.Sqrt(dx * dx + dy * dy), Mathf.Atan2(dy, dx)));
            }
        }
        texture.Apply();
        var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        sprite.hideFlags = HideFlags.HideAndDontSave;
        return sprite;
    }

    /// <summary>Makes a centred UI picture of the given size under `parent`.</summary>
    public static Image Make(Transform parent, string name, Sprite sprite, float size, Color tint)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(size, size);
        var image = go.GetComponent<Image>();
        image.sprite = sprite;
        image.color = tint;
        image.raycastTarget = false;
        return image;
    }
}
