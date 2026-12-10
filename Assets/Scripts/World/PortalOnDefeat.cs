using UnityEngine;

/// <summary>
/// Put this on a monster to open a portal where it falls (see BattleManager.FinishVictory).
/// The wizard in First Level does not need it: any monster with a BossBarrier opens a portal to the
/// tower roof on its own.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Monster))]
public sealed class PortalOnDefeat : MonoBehaviour
{
    [Tooltip("Scene the portal leads to.")]
    public string destinationScene = Portal.RoofScene;

    public void Open()
    {
        Portal.Spawn(transform.position, destinationScene);
    }
}
