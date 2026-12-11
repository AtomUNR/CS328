using TMPro;
using UnityEngine;

/// <summary>
/// Keeps the roof dragon sealed until every other enemy on the roof has been defeated. While sealed, pressing Z
/// near the dragon does nothing and a counter shows how many are left. Same wording and colours as the
/// First Level's boss gate.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(BattleInteraction))]
public sealed class DragonSeal : MonoBehaviour
{
    [Tooltip("Every listed enemy must be defeated (and gone from the scene) before the dragon can be fought.")]
    public Monster[] requiredEnemies;
    public BattleManager battleManager;
    public TMP_FontAsset labelFont;
    [Tooltip("Where the counter appears, in world units from the dragon.")]
    public Vector2 labelOffset = new Vector2(0f, -1.6f);

    public bool IsUnlocked { get; private set; }

    private BattleInteraction interaction;
    private TextMeshPro label;
    private int previousRemaining = -1;

    private void Awake()
    {
        interaction = GetComponent<BattleInteraction>();
        if (requiredEnemies == null || requiredEnemies.Length == 0)
        {
            enabled = false;
            return;
        }
        interaction.enabled = false;

        var textObject = new GameObject("DragonSealLabel");
        textObject.transform.position = transform.position + (Vector3)labelOffset;
        label = textObject.AddComponent<TextMeshPro>();
        if (labelFont != null) label.font = labelFont;
        label.fontSize = 4f;
        label.alignment = TextAlignmentOptions.Center;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.rectTransform.sizeDelta = new Vector2(10f, 0.6f);
        label.color = new Color32(166, 233, 255, 255);
        label.outlineWidth = 0.12f;
        label.outlineColor = Color.black;
        label.sortingOrder = 200;
    }

    private void Update()
    {
        if (IsUnlocked || (battleManager != null && battleManager.IsInBattle)) return;
        int remaining = 0;
        foreach (Monster enemy in requiredEnemies)
        {
            // Victory disables the enemy after its rewards are collected, so a living or merely hidden one still counts.
            if (enemy == null || !enemy.IsDefeated || enemy.gameObject.activeSelf) remaining++;
        }
        if (remaining != previousRemaining)
        {
            label.text = "DEFEAT ALL ENEMIES  " + (requiredEnemies.Length - remaining) + "/" + requiredEnemies.Length;
            previousRemaining = remaining;
        }
        if (remaining != 0) return;
        IsUnlocked = true;
        interaction.enabled = true;
        label.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (label != null) Destroy(label.gameObject);
    }
}
