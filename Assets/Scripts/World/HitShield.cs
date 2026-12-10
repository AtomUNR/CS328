using UnityEngine;

/// <summary>
/// The Ember Ward: a shield that soaks the next few hits, in the dodge phase and from hazards in the world.
/// Lives on the player (added by <see cref="EmberWardPickup"/>). A glowing ring around the player shows how many
/// charges are left.
/// </summary>
public sealed class HitShield : MonoBehaviour
{
    public const int MaxCharges = 3;

    public int Charges { get; private set; }

    private Transform[] rings;

    public void Add(int charges)
    {
        Charges = Mathf.Clamp(Charges + Mathf.Max(0, charges), 0, MaxCharges);
        Refresh();
    }

    /// <summary>Uses up one charge if there is one. Returns true when the hit was blocked.</summary>
    public bool TryAbsorb()
    {
        if (Charges <= 0) return false;
        Charges--;
        Refresh();
        DamagePopup.Spawn(transform.position + Vector3.up * 1.1f, "BLOCKED", new Color32(255, 190, 90, 255), null, 400);
        return true;
    }

    private void Awake()
    {
        rings = new Transform[MaxCharges];
        for (int i = 0; i < MaxCharges; i++)
        {
            var go = new GameObject("WardRing" + i, typeof(SpriteRenderer));
            go.transform.SetParent(transform, false);
            var sr = go.GetComponent<SpriteRenderer>();
            sr.sprite = HazardFx.Ring;
            sr.color = new Color(1f, 0.74f, 0.35f, 0.9f - i * 0.2f);
            sr.sortingOrder = 300 + i;
            rings[i] = go.transform;
        }
        Refresh();
    }

    private void Refresh()
    {
        if (rings == null) return;
        for (int i = 0; i < rings.Length; i++)
            if (rings[i] != null) rings[i].gameObject.SetActive(i < Charges);
    }

    private void Update()
    {
        if (rings == null) return;
        for (int i = 0; i < rings.Length; i++)
        {
            if (rings[i] == null || !rings[i].gameObject.activeSelf) continue;
            float pulse = 1f + 0.06f * Mathf.Sin(Time.time * 5f + i);
            rings[i].localScale = Vector3.one * (1.1f + i * 0.28f) * pulse;
            rings[i].localPosition = new Vector3(0f, 0.15f, 0f);
        }
    }
}
