using UnityEngine;

/// <summary>
/// The Ember Ward power-up. Walk into the glowing orb to gain a shield that blocks the next
/// <see cref="charges"/> hits (battle dodge phase and hazards). It bobs gently until picked up.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public sealed class EmberWardPickup : MonoBehaviour
{
    [SerializeField, Range(1, HitShield.MaxCharges)] private int charges = 2;
    [SerializeField] private AudioClip pickupSound;

    private Vector3 home;
    private bool taken;

    private void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;
        home = transform.position;
    }

    private void Update()
    {
        transform.position = home + Vector3.up * (Mathf.Sin(Time.time * 2.4f) * 0.12f);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (taken) return;
        Player player = other.GetComponentInParent<Player>();
        if (player == null) return;
        taken = true;
        HitShield shield = player.GetComponent<HitShield>();
        if (shield == null) shield = player.gameObject.AddComponent<HitShield>();
        shield.Add(charges);
        if (pickupSound != null) AudioSource.PlayClipAtPoint(pickupSound, transform.position, 0.8f);
        DamagePopup.Spawn(transform.position + Vector3.up * 0.8f, "EMBER WARD x" + shield.Charges,
            new Color32(255, 190, 90, 255), null, 400);
        Destroy(gameObject);
    }
}
