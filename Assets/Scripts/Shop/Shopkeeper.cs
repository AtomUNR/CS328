using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Put on the shopkeeper (needs a trigger collider around them). Press Z near them to open the shop:
/// Up/Down choose, Z buys, X leaves. Items come from the ShopCatalog.
/// </summary>
public sealed class Shopkeeper : MonoBehaviour
{
    [SerializeField] private ShopCatalog catalog;
    [SerializeField] private TMP_FontAsset font;
    [SerializeField] private string greeting = "* Welcome. Take a look.";

    private readonly List<Collider2D> nearby = new List<Collider2D>();
    private Player player;
    private PlayerInventory inventory;
    private GameObject canvasObject;
    private TextMeshProUGUI listText;
    private TextMeshProUGUI footerText;
    private int selected;
    private bool open;
    private float openedAt;

    private void OnTriggerEnter2D(Collider2D other) { if (other.GetComponentInParent<Player>() != null && !nearby.Contains(other)) nearby.Add(other); }
    private void OnTriggerExit2D(Collider2D other) { nearby.Remove(other); }

    private void Update()
    {
        Keyboard keys = Keyboard.current;
        if (keys == null) return;

        if (!open)
        {
            nearby.RemoveAll(c => c == null);
            if (nearby.Count > 0 && keys.zKey.wasPressedThisFrame && !InBattle()) Open();
            return;
        }

        int count = catalog != null ? catalog.entries.Length : 0;
        if (keys.xKey.wasPressedThisFrame || keys.cKey.wasPressedThisFrame || keys.escapeKey.wasPressedThisFrame) { Close(); return; }
        if (count > 0)
        {
            if (keys.downArrowKey.wasPressedThisFrame || keys.sKey.wasPressedThisFrame) selected = (selected + 1) % count;
            if (keys.upArrowKey.wasPressedThisFrame || keys.wKey.wasPressedThisFrame) selected = (selected + count - 1) % count;
            if (keys.zKey.wasPressedThisFrame && Time.unscaledTime - openedAt > 0.2f) Buy(catalog.entries[selected]);
        }
        Refresh(null);
    }

    private static bool InBattle()
    {
        var battle = FindAnyObjectByType<BattleManager>();
        return battle != null && battle.IsInBattle;
    }

    private void Open()
    {
        player = FindAnyObjectByType<Player>();
        if (player == null) return;
        inventory = player.GetComponent<PlayerInventory>();
        open = true;
        openedAt = Time.unscaledTime;
        selected = 0;
        SetPlayerFrozen(true);
        BuildUI();
        Refresh(greeting);
    }

    private void Close()
    {
        open = false;
        SetPlayerFrozen(false);
        if (canvasObject != null) Destroy(canvasObject);
    }

    private void OnDisable() { if (open) Close(); }

    private void SetPlayerFrozen(bool frozen)
    {
        if (player == null) return;
        var movement = player.GetComponent<CharacterMovement>();
        if (movement != null) movement.enabled = !frozen;
        var body = player.GetComponent<Rigidbody2D>();
        if (body != null && frozen) body.linearVelocity = Vector2.zero;
    }

    private void Buy(ShopCatalog.Entry entry)
    {
        if (entry.item == null) return;
        if (player.Money < entry.price) { Refresh("* Not enough money."); return; }
        if (inventory == null || !inventory.TryAddItem(entry.item)) { Refresh("* Your inventory is full."); return; }
        player.TrySpendMoney(entry.price);
        Refresh("* Bought " + entry.item.ItemName + ".");
    }

    private string lastMessage = "";

    private void Refresh(string message)
    {
        if (message != null) lastMessage = message;
        if (listText == null) return;
        var sb = new System.Text.StringBuilder();
        if (catalog == null || catalog.entries.Length == 0) sb.Append("  (nothing for sale yet)\n");
        else
            for (int i = 0; i < catalog.entries.Length; i++)
            {
                var e = catalog.entries[i];
                string name = e.item != null ? e.item.ItemName : "???";
                sb.Append(i == selected ? "> " : "  ").Append(name).Append("  -  ").Append(e.price).Append("G\n");
            }
        listText.text = sb.ToString();
        string desc = catalog != null && catalog.entries.Length > 0 && catalog.entries[selected].item != null ? catalog.entries[selected].item.Description : "";
        footerText.text = lastMessage + "\n" + desc + "\n\nMoney: " + (player != null ? player.Money : 0) + "G     Z: buy   X: leave";
    }

    private void BuildUI()
    {
        canvasObject = new GameObject("ShopUI", typeof(Canvas), typeof(CanvasScaler));
        var canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20000;
        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        var panel = new GameObject("Panel", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        panel.transform.SetParent(canvasObject.transform, false);
        var rt = (RectTransform)panel.transform;
        rt.anchorMin = new Vector2(0.15f, 0.12f);
        rt.anchorMax = new Vector2(0.85f, 0.88f);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        panel.GetComponent<UnityEngine.UI.Image>().color = Color.black;
        var outline = panel.AddComponent<Outline>();
        outline.effectColor = Color.white;
        outline.effectDistance = new Vector2(6, 6);

        listText = MakeText(panel.transform, new Vector2(0.04f, 0.38f), new Vector2(0.96f, 0.96f), 44);
        footerText = MakeText(panel.transform, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.36f), 34);
    }

    private TextMeshProUGUI MakeText(Transform parent, Vector2 min, Vector2 max, float size)
    {
        var go = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = min; rt.anchorMax = max; rt.offsetMin = rt.offsetMax = Vector2.zero;
        var t = go.GetComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.fontSize = size;
        t.color = Color.white;
        t.alignment = TextAlignmentOptions.TopLeft;
        t.textWrappingMode = TextWrappingModes.Normal;
        return t;
    }
}
