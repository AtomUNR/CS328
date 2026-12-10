using System;
using UnityEngine;

public enum RoomCameraMode
{
    Locked,             // one fixed screen, the room is framed like a stage
    ScrollHorizontal,   // the camera follows the player left and right
    ScrollVertical      // the camera follows the player up and down
}

/// <summary>
/// One self-contained room (a "stage in a void"). The Room object sits at the CENTER of the room;
/// Size is in world units (1 unit = 1 tile). The RoomCamera frames the current room and
/// RoomDoors move the player between rooms.
/// </summary>
public sealed class Room : MonoBehaviour
{
    public RoomCameraMode cameraMode = RoomCameraMode.Locked;
    public Vector2 size = new Vector2(20f, 12f);
    [Tooltip("Inside the tower (used for the interior music).")]
    public bool isInterior;
    public string displayName = "Room";
    [Tooltip("Colour of the empty space around the room (black for most rooms, sky for the roof).")]
    public Color voidColor = Color.black;

    public static Room Current { get; private set; }
    public static event Action<Room> Entered;

    public Rect Bounds => new Rect((Vector2)transform.position - size * 0.5f, size);

    public void Enter()
    {
        Current = this;
        Entered?.Invoke(this);
    }

    public Transform GetSpawn(string spawnName)
    {
        Transform spawns = transform.Find("Spawns");
        Transform found = spawns != null ? spawns.Find(spawnName) : null;
        return found != null ? found : transform;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(transform.position, new Vector3(size.x, size.y, 0f));
    }
}
