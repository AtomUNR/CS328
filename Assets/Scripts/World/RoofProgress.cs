using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Remembers that the player fell off the tower roof. When the wizard's room (First Level) loads after a fall, the wizard
/// is already beaten: he is gone and the portal he dropped is waiting, so the only way back up is to walk into it and
/// climb the tower again. Nothing here runs unless a hazard on the roof sets <see cref="FellFromRoof"/>.
/// </summary>
public static class RoofProgress
{
    public const string WizardRoomScene = "First Level";

    public static bool FellFromRoof;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Hook()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!FellFromRoof || scene.name != WizardRoomScene) return;
        BossBarrier barrier = Object.FindAnyObjectByType<BossBarrier>();
        if (barrier == null) return;
        FellFromRoof = false;

        // The wizard was beaten to get to the roof: he stays gone and his portal is open.
        Vector3 spot = barrier.transform.position;
        barrier.gameObject.SetActive(false);
        Portal.Spawn(spot, Portal.RoofScene);

        // Land the player just in front of the portal.
        Player player = Object.FindAnyObjectByType<Player>();
        if (player == null) return;
        Vector3 landing = spot + Vector3.down * 1.8f;
        Rigidbody2D body = player.GetComponent<Rigidbody2D>();
        if (body != null) body.position = landing;
        player.transform.position = landing;
        Physics2D.SyncTransforms();
        EnterWizardRoom();
    }

    // The wizard's room is the tower interior, a separate part of the map: show it, and switch off the entrance
    // transition (the player is already inside).
    private static void EnterWizardRoom()
    {
        TowerEntranceTransition entrance = Object.FindAnyObjectByType<TowerEntranceTransition>();
        if (entrance != null) entrance.enabled = false;

        GameObject interior = GameObject.Find("TowerInteriorMap");
        Transform background = interior != null ? interior.transform.Find("Background") : null;
        SpriteRenderer map = background != null ? background.GetComponent<SpriteRenderer>() : null;
        CameraFollow camera = Object.FindAnyObjectByType<CameraFollow>();
        Player player = Object.FindAnyObjectByType<Player>();
        if (camera == null || map == null || player == null) return;
        camera.SetTarget(player.transform);
        camera.SetMapBackground(map);
    }
}
