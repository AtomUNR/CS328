using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// A swirling blue portal. With a destination scene it is a doorway: walking into it loads that scene.
/// With no destination it is just scenery (the arrival portal on the tower roof).
///
/// The swirl is drawn in code, so there are no art files to assign. Portal.Spawn() creates one at runtime.
/// </summary>
public sealed class Portal : MonoBehaviour
{
    /// <summary>The scene the wizard's portal leads to.</summary>
    public const string RoofScene = "Tower Roof";

    [Tooltip("Scene to load when the player walks in. Leave empty for a decorative portal.")]
    public string destinationScene = "";
    [Min(0.5f)] public float size = 2.6f;
    public int sortingOrder = -50;

    private Transform outer, inner;
    private float opened;
    private bool used;

    private static Sprite swirlSprite;

    public static Portal Spawn(Vector3 position, string destination)
    {
        var go = new GameObject("Portal");
        go.transform.position = new Vector3(position.x, position.y, 0f);
        Portal portal = go.AddComponent<Portal>();
        portal.destinationScene = destination;
        return portal;
    }

    private void Awake()
    {
        outer = MakeLayer("Outer", 1f, 1f);
        inner = MakeLayer("Inner", 0.62f, 0.8f);

        // Always add the trigger: Spawn() sets the destination only after Awake has run. A portal with no destination
        // ignores the player (see OnTriggerEnter2D).
        var trigger = gameObject.AddComponent<CircleCollider2D>();
        trigger.isTrigger = true;
        trigger.radius = size * 0.28f;
    }

    private Transform MakeLayer(string layerName, float scale, float alpha)
    {
        var go = new GameObject(layerName, typeof(SpriteRenderer));
        go.transform.SetParent(transform, false);
        var sr = go.GetComponent<SpriteRenderer>();
        sr.sprite = SwirlSprite();
        sr.sortingOrder = sortingOrder + (scale < 1f ? 1 : 0);
        sr.color = new Color(1f, 1f, 1f, alpha);
        go.transform.localScale = Vector3.one * size * scale;
        return go.transform;
    }

    private void Update()
    {
        // Opens up from nothing, then spins and pulses.
        opened = Mathf.Min(1f, opened + Time.unscaledDeltaTime * 2.5f);
        float pulse = 1f + 0.05f * Mathf.Sin(Time.time * 3f);
        float open = Mathf.SmoothStep(0f, 1f, opened);
        outer.localRotation = Quaternion.Euler(0f, 0f, Time.time * -55f);
        inner.localRotation = Quaternion.Euler(0f, 0f, Time.time * 95f);
        outer.localScale = Vector3.one * size * pulse * open;
        inner.localScale = Vector3.one * size * 0.62f * pulse * open;
    }

    private void OnTriggerEnter2D(Collider2D other) { TryEnter(other); }

    // The wizard's portal appears while the battle is still wrapping up, with the player standing next to it:
    // keep checking while they stay inside, or they would have to step out and back in.
    private void OnTriggerStay2D(Collider2D other) { TryEnter(other); }

    private void TryEnter(Collider2D other)
    {
        if (used || string.IsNullOrEmpty(destinationScene)) return;
        if (other.GetComponentInParent<Player>() == null) return;
        BattleManager battle = FindAnyObjectByType<BattleManager>();
        if (battle != null && battle.IsInBattle) return;
        if (!Application.CanStreamedLevelBeLoaded(destinationScene))
        {
            Debug.LogError("Portal: scene '" + destinationScene + "' is not in the Build Settings. " +
                           "Run Tools > Battle Tower > Rebuild Tower Roof scene.", this);
            return;
        }
        used = true;
        SceneManager.LoadScene(destinationScene);
    }

    // A 56x56 pixel-art spiral: blue arms that fade out toward a ragged rim, with a bright core.
    private static Sprite SwirlSprite()
    {
        if (swirlSprite != null) return swirlSprite;
        const int n = 56;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            name = "PortalSwirl"
        };
        var pixels = new Color32[n * n];
        float c = (n - 1) * 0.5f;
        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                float dx = x - c, dy = y - c;
                float r = Mathf.Sqrt(dx * dx + dy * dy) / c;                 // 0 centre .. 1 rim
                float a = Mathf.Atan2(dy, dx);
                // Three spiral arms; the phase shifts with the radius so they curl.
                float arm = 0.5f + 0.5f * Mathf.Sin(a * 3f + r * 9f);
                float edge = r < 0.88f ? 1f : Mathf.Clamp01((1f - r) / 0.12f);
                Color32 px = new Color32(0, 0, 0, 0);
                if (r < 1f && edge > 0.35f)
                {
                    float t = Mathf.Clamp01(arm * 0.75f + (1f - r) * 0.35f);
                    // dark navy -> sky blue -> white-blue
                    Color col = Color.Lerp(new Color(0.05f, 0.25f, 0.75f), new Color(0.35f, 0.85f, 1f), t);
                    if (t > 0.86f || r < 0.14f) col = Color.Lerp(col, Color.white, 0.8f);
                    px = col;
                    px.a = (byte)(255 * Mathf.Lerp(0.55f, 1f, t));
                }
                pixels[y * n + x] = px;
            }
        }
        tex.SetPixels32(pixels);
        tex.Apply(false, true);
        swirlSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
        return swirlSprite;
    }
}
