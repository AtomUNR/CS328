using UnityEngine;


public class CharacterStats : MonoBehaviour
{
    [Header("Health")]
    [SerializeField, Min(1)] private int maxHP = 100;

    [Header("Magic")]
    [SerializeField, Min(1)] private int MPmax = 100;

    public int MaxHP => maxHP;
    public int CurrentHP { get; private set; }

    public int MaxMP => MPmax;
    public int CurrentMP { get; private set; }

    private void Awake()
    {
        maxHP = Mathf.Max(1, maxHP);
        MPmax = Mathf.Max(1, MPmax);

        CurrentHP = maxHP;
        CurrentMP = MPmax;
    }

    /// <summary>
    /// Changes the maximums (used when the player levels up). The amount gained is also added to the current
    /// HP and MP, so a level-up never leaves you lower than before; the maximum never drops below 1.
    /// </summary>
    public void SetMaxValues(int newMaxHP, int newMaxMP)
    {
        newMaxHP = Mathf.Max(1, newMaxHP);
        newMaxMP = Mathf.Max(1, newMaxMP);
        int gainedHP = newMaxHP - maxHP;
        int gainedMP = newMaxMP - MPmax;
        maxHP = newMaxHP;
        MPmax = newMaxMP;
        if (gainedHP > 0 && CurrentHP > 0) CurrentHP += gainedHP;
        if (gainedMP > 0) CurrentMP += gainedMP;
        CurrentHP = Mathf.Min(CurrentHP, maxHP);
        CurrentMP = Mathf.Min(CurrentMP, MPmax);
    }

    public void TakeDamage(int amount)
    {
        if (amount <= 0)
            return;

        CurrentHP = Mathf.Max(CurrentHP - amount, 0);
    }

    public void RestoreHP(int amount)
    {
        if (amount <= 0)
            return;

        CurrentHP = Mathf.Min(CurrentHP + amount, maxHP);
    }

    public bool TrySpendMP(int amount)
    {
        if (amount <= 0 || CurrentMP < amount)
            return false;

        CurrentMP -= amount;
        return true;
    }

    public void RestoreMP(int amount)
    {
        if (amount <= 0)
            return;

        CurrentMP = Mathf.Min(CurrentMP + amount, MPmax);
    }
}