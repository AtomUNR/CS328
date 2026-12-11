using UnityEngine;

/// <summary>Put on a Room to make it the room the game starts in.</summary>
[RequireComponent(typeof(Room))]
public sealed class RoomStart : MonoBehaviour
{
    private void Start()
    {
        GetComponent<Room>().Enter();
    }
}
