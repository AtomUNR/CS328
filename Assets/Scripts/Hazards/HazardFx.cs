using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Shared pieces for the Tower Summit hazards: tiny pixel pictures, and one way to hurt the player.</summary>
public static class HazardFx
{
    private static Sprite square, ring;

    public static Sprite Square
    {
        get
        {
            if (square == null)
            {
                var t = new Texture2D(1, 1) { filterMode = FilterMode.Point, hideFlags = HideFlags.HideAndDontSave };
                t.SetPixel(0, 0, Color.white);
                t.Apply();
                square = Sprite.Create(t, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
                square.hideFlags = HideFlags.HideAndDontSave;
            }
            return square;
        }
    }

    /// <summary>A thin white ring, one world unit across, to tint.</summary>
    private static Sprite thinRing;

    /// <summary>A fine, one-pixel-band ring for big range markers (the shield uses the chunkier Ring).</summary>
    public static Sprite ThinRing
    {
        get
        {
            if (thinRing == null)
            {
                const int size = 128;
                var t = new Texture2D(size, size, TextureFormat.RGBA32, false)
                { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
                float c = (size - 1) * 0.5f;
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                        Color col = d > 63.5f ? Color.clear : d > 62f ? new Color32(12, 12, 17, 255) : d > 60f ? Color.white : d > 58.5f ? new Color32(12, 12, 17, 255) : Color.clear;
                        t.SetPixel(x, y, col);
                    }
                t.Apply();
                thinRing = Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
                thinRing.hideFlags = HideFlags.HideAndDontSave;
            }
            return thinRing;
        }
    }

    public static Sprite Ring
    {
        get
        {
            if (ring == null)
            {
                const int size = 32;
                var t = new Texture2D(size, size, TextureFormat.RGBA32, false)
                { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
                float c = (size - 1) * 0.5f;
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                        Color col = d > 15.5f ? Color.clear : d > 14f ? new Color32(12, 12, 17, 255) : d > 11.5f ? Color.white
                                  : d > 10f ? new Color32(12, 12, 17, 255) : Color.clear;
                        t.SetPixel(x, y, col);
                    }
                t.Apply();
                ring = Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
                ring.hideFlags = HideFlags.HideAndDontSave;
            }
            return ring;
        }
    }

    public static SpriteRenderer Make(Transform parent, string name, Sprite sprite, Color color, int order)
    {
        var go = new GameObject(name, typeof(SpriteRenderer));
        go.transform.SetParent(parent, false);
        var sr = go.GetComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = order;
        return sr;
    }

    /// <summary>
    /// Damages the player the way the other traps do (popup, game over on death). An Ember Ward blocks it instead.
    /// Returns true if damage was dealt.
    /// </summary>
    public static bool Hurt(Player player, int damage, Color popupColor)
    {
        if (player == null || player.Stats == null || player.Stats.CurrentHP <= 0 || damage <= 0) return false;
        HitShield shield = player.GetComponent<HitShield>();
        if (shield != null && shield.TryAbsorb()) return false;

        int before = player.Stats.CurrentHP;
        player.Stats.TakeDamage(damage);
        DamagePopup.Spawn(player.transform.position + Vector3.up * 1.1f, "-" + (before - player.Stats.CurrentHP),
            popupColor, null, 400);

        if (player.Stats.CurrentHP > 0) return true;
        Behaviour movement = Movement(player);
        if (movement != null) movement.enabled = false;
        string scene = "Game Over";
        if (Application.CanStreamedLevelBeLoaded(scene))
        {
            GameOverController.RetrySceneName = player.gameObject.scene.name;
            Time.timeScale = 1f;
            SceneManager.LoadScene(scene);
        }
        return true;
    }

    /// <summary>Moves the player without fighting PlayerMovement (which sets velocity every physics step).</summary>
    public static void Nudge(Player player, Vector2 delta)
    {
        Rigidbody2D body = player.GetComponent<Rigidbody2D>();
        if (body != null) body.position += delta;
        else player.transform.position += (Vector3)delta;
    }

    /// <summary>True while the player is in the middle of a battle or has no control, so hazards should pause.</summary>
    public static bool PlayerBusy(Player player, BattleManager battle)
    {
        if (player == null || player.Stats == null || player.Stats.CurrentHP <= 0) return true;
        if (battle != null && battle.IsInBattle) return true;
        Behaviour movement = Movement(player);
        return movement != null && !movement.isActiveAndEnabled;
    }

    /// <summary>
    /// The player spirals into a hole (shrinks, spins, slides to it) and then drops down the tower to the wizard's room
    /// (the First Level), where the portal the wizard left behind is the only way back up. See RoofProgress.
    /// </summary>
    public static System.Collections.IEnumerator FallToWizardRoom(Player player, Vector3 hole, float duration = 0.8f)
    {
        SetControl(player, false);
        Transform t = player.transform;
        Vector3 startScale = t.localScale, startPosition = t.position;
        for (float time = 0f; time < duration; time += Time.deltaTime)
        {
            float k = time / duration;
            t.position = Vector3.Lerp(startPosition, hole, k);
            t.localScale = startScale * (1f - k);
            t.rotation = Quaternion.Euler(0f, 0f, 540f * k);
            yield return null;
        }
        RoofProgress.FellFromRoof = true;
        SceneManager.LoadScene(RoofProgress.WizardRoomScene);
    }

    /// <summary>Turns the player's walking on or off (used while they fall).</summary>
    public static void SetControl(Player player, bool on)
    {
        Behaviour movement = Movement(player);
        if (movement != null) movement.enabled = on;
        Rigidbody2D body = player.GetComponent<Rigidbody2D>();
        if (!on && body != null) body.linearVelocity = Vector2.zero;
    }

    // The scene's player uses CharacterMovement; the others are older versions.
    private static Behaviour Movement(Player player)
    {
        Behaviour movement = player.GetComponent<CharacterMovement>();
        if (movement == null) movement = player.GetComponent<AnimatedPlayerMovement>();
        return movement != null ? movement : player.GetComponent<PlayerMovement>();
    }
}
