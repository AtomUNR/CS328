using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A doorway between two rooms. Walking into it cuts to black, moves the player to the target room's spawn
/// point, and cuts back. Doors are trigger colliders placed in a gap of a room's wall.
/// </summary>
[RequireComponent(typeof(BoxCollider2D))]
public sealed class RoomDoor : MonoBehaviour
{
    public Room targetRoom;
    [Tooltip("Name of a child under the target room's 'Spawns' object.")]
    public string targetSpawn = "Default";

    private void Awake()
    {
        GetComponent<BoxCollider2D>().isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        Player player = other.GetComponentInParent<Player>();
        if (player == null || targetRoom == null) return;
        BattleManager battle = FindAnyObjectByType<BattleManager>();
        if (battle != null && battle.IsInBattle) return;
        RoomTransition.Go(player, targetRoom, targetSpawn);
    }
}

/// <summary>Instant cut-to-black used by RoomDoor. Builds its own overlay, so there is nothing to set up.</summary>
public sealed class RoomTransition : MonoBehaviour
{
    private static RoomTransition instance;
    private static bool busy;

    private Image black;

    public static bool IsBusy => busy;

    public static void Go(Player player, Room room, string spawnName)
    {
        if (busy) return;
        if (instance == null) Create();
        instance.StartCoroutine(instance.Run(player, room, spawnName));
    }

    private static void Create()
    {
        var go = new GameObject("RoomTransition");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<RoomTransition>();
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 25000;
        var imageObject = new GameObject("Black", typeof(RectTransform));
        imageObject.transform.SetParent(go.transform, false);
        var rect = (RectTransform)imageObject.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        instance.black = imageObject.AddComponent<Image>();
        instance.black.color = Color.black;
        instance.black.raycastTarget = false;
        instance.black.enabled = false;
    }

    private IEnumerator Run(Player player, Room room, string spawnName)
    {
        busy = true;
        black.enabled = true;
        Rigidbody2D body = player.GetComponent<Rigidbody2D>();
        if (body != null) body.linearVelocity = Vector2.zero;
        yield return new WaitForSecondsRealtime(0.08f);

        Transform spawn = room.GetSpawn(spawnName);
        Vector3 destination = new Vector3(spawn.position.x, spawn.position.y, player.transform.position.z);
        if (body != null) body.position = destination;
        player.transform.position = destination;
        Physics2D.SyncTransforms();
        room.Enter();

        yield return new WaitForSecondsRealtime(0.08f);
        black.enabled = false;
        // Ignore the door we arrived next to for a moment so the player isn't sent straight back.
        yield return new WaitForSecondsRealtime(0.25f);
        busy = false;
    }
}
