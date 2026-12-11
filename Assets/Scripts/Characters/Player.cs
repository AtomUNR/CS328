using UnityEngine;

[RequireComponent(typeof(CharacterStats), typeof(PlayerInventory))]
public class Player : MonoBehaviour
{
    [Header("Identity")]
    [SerializeField] private string playerName = "DEFAULT";

    [Header("Starting Progress")]
    [SerializeField, Min(1)] private int startingLevel = 1;
    [SerializeField, Min(0)] private int startingXP = 0;

    [Header("Money")]
    [SerializeField, Min(0)] private int startingMoney = 0;

    [Header("Leveling")]
    [Tooltip("XP needed for the next level = current level × this value.")]
    [SerializeField, Min(1)] private int xpPerLevel = 100;

    [Header("Combat (level 1 values)")]
    [SerializeField, Min(1)] private int attackDamage = 5;

    [Header("Gained each level after the first")]
    [SerializeField, Min(0)] private int attackPerLevel = 1;
    [SerializeField, Min(0)] private int maxHPPerLevel = 4;
    [SerializeField, Min(0)] private int maxMPPerLevel = 3;

    public string DisplayName => playerName;
    public int Level { get; private set; }
    public int CurrentXP { get; private set; }
    public int XPToNextLevel => Level * xpPerLevel;
    public int Money { get; private set; }

    /// <summary>Attack at the current level: the level 1 value plus the gain for each level after the first.</summary>
    public int AttackDamage => attackDamage + (Level - 1) * attackPerLevel;

    public CharacterStats Stats { get; private set; }

    public PlayerInventory Inventory { get; private set; }

    // Max HP / MP at level 1, read once from the CharacterStats the scene gives us.
    private int baseMaxHP, baseMaxMP;

    private void Awake()
    {
        Stats = GetComponent<CharacterStats>();
        Inventory = GetComponent<PlayerInventory>();

        xpPerLevel = Mathf.Max(1, xpPerLevel);
        Level = Mathf.Max(1, startingLevel);
        CurrentXP = 0;
        Money = Mathf.Max(0, startingMoney);
        baseMaxHP = Stats.MaxHP;
        baseMaxMP = Stats.MaxMP;
        ApplyLevelStats();

        GainXP(startingXP);
    }

    public void GainXP(int amount)
    {
        if (amount <= 0)
            return;

        CurrentXP += amount;

        int levelBefore = Level;
        while (CurrentXP >= XPToNextLevel)
        {
            CurrentXP -= XPToNextLevel;
            Level++;
        }

        if (Level == levelBefore) return;
        ApplyLevelStats();
        if (Time.timeSinceLevelLoad > 0.5f)
            DamagePopup.Spawn(transform.position + Vector3.up * 1.2f, "LEVEL UP!  LV " + Level,
                new Color32(255, 235, 120, 255), null, 400);
    }

    // Max HP and MP grow with the level; the amount gained is added to the current HP/MP as well.
    private void ApplyLevelStats()
    {
        int levelsGained = Level - 1;
        Stats.SetMaxValues(baseMaxHP + levelsGained * maxHPPerLevel, baseMaxMP + levelsGained * maxMPPerLevel);
    }

    public void AddMoney(int amount)
    {
        if (amount <= 0)
            return;

        // Prevent exceeding the largest value an int can hold.
        Money += Mathf.Min(amount, int.MaxValue - Money);
    }

    public bool TrySpendMoney(int amount)
    {
        if (amount < 0 || Money < amount)
            return false;

        Money -= amount;
        return true;
    }
}