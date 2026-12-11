using UnityEngine;

/// <summary>
/// Marks the monster that ends a level. Beating it shows the congratulations screen
/// (see BattleManager.FinishVictory). It needs no settings.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Monster))]
public sealed class LevelBoss : MonoBehaviour
{
}
