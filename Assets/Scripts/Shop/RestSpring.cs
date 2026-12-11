using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>A spot that fully heals the player when they press Z next to it (needs a trigger collider).</summary>
public sealed class RestSpring : MonoBehaviour
{
    private int playersNearby;

    private void OnTriggerEnter2D(Collider2D other) { if (other.GetComponentInParent<Player>() != null) playersNearby++; }
    private void OnTriggerExit2D(Collider2D other) { if (other.GetComponentInParent<Player>() != null) playersNearby = Mathf.Max(0, playersNearby - 1); }

    private void OnDisable() { playersNearby = 0; }

    private void Update()
    {
        if (playersNearby <= 0 || Keyboard.current == null || !Keyboard.current.zKey.wasPressedThisFrame) return;
        var player = FindAnyObjectByType<Player>();
        if (player == null) return;
        var stats = player.GetComponent<CharacterStats>();
        if (stats == null) return;
        stats.RestoreHP(stats.MaxHP);
        stats.RestoreMP(9999);
        Debug.Log("Rest spring: healed.");
    }
}
