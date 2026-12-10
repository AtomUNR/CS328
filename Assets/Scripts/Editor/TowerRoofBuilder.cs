#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

/// <summary>
/// Builds the "Tower Roof" scene from the level sketch: the top of the Battle Tower, where the player arrives
/// through the blue portal the wizard leaves behind (see Portal and BattleManager.FinishVictory).
///
///   - a stepped, battlemented wall runs across the back (it rises toward the middle, where the dragon sits)
///   - a ragged cliff edge closes the right side, with open sky and clouds beyond it
///   - a crown on a dais in the middle of the roof
///   - the arrival portal near the bottom, where the player starts
///   - an empty "DragonRestPoint" at the top middle, where the dragon's feet rest (the dragon is not built here)
///
/// Run it from the menu: Tools / Battle Tower / Rebuild Tower Roof scene. It copies the Tower Climb scene
/// (player, battle HUD and audio are already wired there) and removes everything but the player and HUD, so it
/// can be run again at any time. The layout tables below are in tiles, measured from the sketch.
/// </summary>
public static class TowerRoofBuilder
{
    public const string ScenePath = "Assets/Scenes/Tower Roof.unity";
    private const string ArtFolder = "Assets/Art/Tiles/roof";
    private const int LastRoofColumn = 26;                  // columns beyond this are open sky
    private const int W = 32, H = 18;                       // the room, in tiles (the camera shows 32 x 18)
    private static readonly Color32 SkyColor = new Color32(58, 74, 118, 255);

    // Row (counted from the top) of the back wall's top edge, for each column. The wall is two rows thick, so
    // the floor starts two rows lower. It climbs from the left toward the middle, then stays high across the
    // spot where the dragon sits, then dips toward the cliff.
    private static readonly int[] WallTop =
    {
        5, 5, 5, 4, 4, 4, 3, 3,       //  0.. 7
        3, 2, 2, 2, 1, 1, 1, 1,       //  8..15
        1, 1, 1, 1, 1, 1, 1, 2,       // 16..23
        2, 2, 2, 3, 3, 3, 3, 3,       // 24..31
    };

    // Last column of the roof on each row (counted from the top). Beyond it is open sky. The edge wanders in
    // and out like the cliff line in the sketch. Rows 0 and 1 have no roof (just the wall and the sky).
    private static readonly int[] Edge =
    {
        -1, -1, 26, 26, 27, 28, 28, 27, 28, 26, 27, 28, 27, 26, 26, 26, 26, 26,
    };

    // Where things are, in tiles from the middle of the room (x to the right, y up).
    private static readonly Vector2 PortalAt = new Vector2(1.5f, -3.5f);
    private static readonly Vector2 CrownAt = new Vector2(0.6f, 2.4f);
    private static readonly Vector2 DragonRestAt = new Vector2(1.6f, 6.5f);

    [MenuItem("Tools/Battle Tower/Rebuild Tower Roof scene")]
    public static void BuildMenu()
    {
        Debug.Log(Build());
    }

    public static string Build()
    {
        var tiles = TowerClimbBuilder.EnsureTiles();
        Dictionary<string, Tile> set = tiles["summit"];
        SetUpArt();

        if (!File.Exists(ScenePath))
        {
            if (!File.Exists(TowerClimbBuilder.ScenePath)) TowerClimbBuilder.Build();
            AssetDatabase.CopyAsset(TowerClimbBuilder.ScenePath, ScenePath);   // Tower Climb itself is never touched
        }
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        TowerClimbBuilder.RemoveOldLevel(scene);
        foreach (Monster m in Object.FindObjectsByType<Monster>(FindObjectsInactive.Include)) Object.DestroyImmediate(m.gameObject);
        foreach (TowerSpikeTrap t in Object.FindObjectsByType<TowerSpikeTrap>(FindObjectsInactive.Include)) Object.DestroyImmediate(t.gameObject);
        foreach (FireTrap t in Object.FindObjectsByType<FireTrap>(FindObjectsInactive.Include)) Object.DestroyImmediate(t.gameObject);
        foreach (CollapsingFloorTrap t in Object.FindObjectsByType<CollapsingFloorTrap>(FindObjectsInactive.Include)) Object.DestroyImmediate(t.gameObject);
        foreach (Portal p in Object.FindObjectsByType<Portal>(FindObjectsInactive.Include)) Object.DestroyImmediate(p.gameObject);
        foreach (string leftover in new[] { "Roof" })
        {
            GameObject old = GameObject.Find(leftover);
            if (old != null) Object.DestroyImmediate(old);
        }

        var root = new GameObject("Roof", typeof(Grid));
        root.GetComponent<Grid>().cellSize = Vector3.one;

        var roomObject = new GameObject("Room_roof");
        roomObject.transform.SetParent(root.transform, false);
        var room = roomObject.AddComponent<Room>();
        room.cameraMode = RoomCameraMode.Locked;
        room.size = new Vector2(W, H);
        room.isInterior = false;
        room.displayName = "Tower Roof";
        room.voidColor = SkyColor;

        Vector3 origin = new Vector3(-W / 2f, -H / 2f, 0f);
        Tilemap floor = TowerClimbBuilder.NewTilemap(roomObject.transform, "Floor", origin, -100, false);
        Tilemap walls = TowerClimbBuilder.NewTilemap(roomObject.transform, "Walls", origin, -90, true);
        BuildTiles(floor, walls, set);

        var spawns = new GameObject("Spawns").transform;
        spawns.SetParent(roomObject.transform, false);
        var content = new GameObject("Content").transform;
        content.SetParent(roomObject.transform, false);

        Transform start = new GameObject("Start").transform;
        start.SetParent(spawns, false);
        start.position = new Vector3(PortalAt.x, PortalAt.y, 0f);

        PlaceScenery(content);
        PlacePlayerAndCamera(start, roomObject);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AddToBuildSettings();
        return "Built " + ScenePath;
    }

    // ------------------------------------------------------------------------------------------ tiles

    // Rows are counted from the top (row 0 is the top of the room); Tilemap cells count from the bottom.
    private static void BuildTiles(Tilemap floor, Tilemap walls, Dictionary<string, Tile> set)
    {
        var isFloor = new bool[W, H];
        var isWall = new bool[W, H];

        for (int x = 0; x <= LastRoofColumn; x++)
        {
            int top = WallTop[x];
            for (int row = top; row < H - 1; row++)
            {
                if (row < top + 2)
                {
                    // Battlements: the top row only exists on every other pair of columns.
                    bool merlon = (x / 2) % 2 == 0;
                    if (row == top && !merlon) continue;
                    isWall[x, row] = true;
                }
                else if (x >= 1 && x <= Edge[row] - 1)
                {
                    isFloor[x, row] = true;
                }
            }
        }

        // Anything that touches the floor but is not floor becomes a solid rim, so the player can never
        // walk off the roof into the sky.
        for (int x = 0; x < W; x++)
            for (int row = 0; row < H; row++)
            {
                if (isFloor[x, row] || isWall[x, row]) continue;
                if (TouchesFloor(isFloor, x, row)) isWall[x, row] = true;
            }

        for (int x = 0; x < W; x++)
        {
            for (int row = 0; row < H; row++)
            {
                var cell = new Vector3Int(x, H - 1 - row, 0);
                if (isFloor[x, row])
                    floor.SetTile(cell, ((x * 7 + row * 13) % 5 == 0) ? set["floor_b"] : set["floor_a"]);
                else if (isWall[x, row])
                    walls.SetTile(cell, IsWall(isWall, x, row - 1) ? set["wall"] : set["wall_top"]);
            }
        }
    }

    private static bool TouchesFloor(bool[,] isFloor, int x, int row)
    {
        for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
            {
                int nx = x + dx, ny = row + dy;
                if (nx >= 0 && ny >= 0 && nx < W && ny < H && isFloor[nx, ny] && (dx == 0 || dy == 0)) return true;
            }
        return false;
    }

    private static bool IsWall(bool[,] isWall, int x, int row)
    {
        return x >= 0 && row >= 0 && x < W && row < H && isWall[x, row];
    }

    // ------------------------------------------------------------------------------------------ scenery

    private static void SetUpArt()
    {
        AssetDatabase.Refresh();
        foreach (string name in new[] { "cloud_1", "cloud_2", "cloud_3", "crown_pedestal" })
        {
            string path = $"{ArtFolder}/{name}.png";
            if (!File.Exists(path))
            {
                Debug.LogWarning("Missing " + path + ". Run: py Tools/Tiles/generate_roof_art.py");
                continue;
            }
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer == null) continue;
            if (importer.textureType == TextureImporterType.Sprite && importer.spritePixelsPerUnit == 20f && importer.filterMode == FilterMode.Point) continue;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 20f;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
        }
    }

    private static void PlaceScenery(Transform content)
    {
        // The arrival portal: scenery only (no destination).
        var portalObject = new GameObject("ArrivalPortal");
        portalObject.transform.SetParent(content, false);
        portalObject.transform.position = new Vector3(PortalAt.x, PortalAt.y, 0f);
        portalObject.AddComponent<Portal>();

        // The crown on its dais.
        Sprite pedestal = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtFolder}/crown_pedestal.png");
        if (pedestal != null)
        {
            Sprite(content, "CrownPedestal", pedestal, CrownAt, 1f, -60);
        }

        // Where the dragon's feet rest. The dragon itself is not part of this level yet: put it here, with
        // a LevelBoss component so beating it shows the congratulations screen.
        var rest = new GameObject("DragonRestPoint");
        rest.transform.SetParent(content, false);
        rest.transform.position = new Vector3(DragonRestAt.x, DragonRestAt.y, 0f);

        // Clouds in the sky: those from the sketch, plus a couple beyond the cliff on the right.
        Cloud(content, "cloud_3", new Vector2(-10.5f, 7.4f), 0.75f);
        Cloud(content, "cloud_2", new Vector2(-13.9f, 4.6f), 1f);
        Cloud(content, "cloud_3", new Vector2(8f, 8.1f), 1.2f);
        Cloud(content, "cloud_1", new Vector2(14.3f, 2.6f), 0.8f);
        Cloud(content, "cloud_2", new Vector2(14.6f, -5.5f), 0.9f);
    }

    private static void Cloud(Transform parent, string art, Vector2 at, float scale)
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtFolder}/{art}.png");
        if (sprite != null) Sprite(parent, "Cloud", sprite, at, scale, -105);
    }

    private static void Sprite(Transform parent, string name, Sprite sprite, Vector2 at, float scale, int order)
    {
        var go = new GameObject(name, typeof(SpriteRenderer));
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(at.x, at.y, 0f);
        go.transform.localScale = new Vector3(scale, scale, 1f);
        var sr = go.GetComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = order;
    }

    // ------------------------------------------------------------------------------------------ player / camera

    private static void PlacePlayerAndCamera(Transform start, GameObject roomObject)
    {
        Player player = Object.FindAnyObjectByType<Player>();
        if (player != null)
        {
            Rigidbody2D body = player.GetComponent<Rigidbody2D>();
            player.transform.position = start.position;
            if (body != null) body.position = start.position;
        }

        Camera cam = Camera.main;
        var roomCamera = cam.GetComponent<RoomCamera>();
        if (roomCamera != null && player != null)
        {
            var so = new SerializedObject(roomCamera);
            so.FindProperty("target").objectReferenceValue = player.transform;
            so.ApplyModifiedProperties();
        }
        cam.transform.position = new Vector3(0f, 0f, -10f);
        cam.backgroundColor = SkyColor;

        if (roomObject.GetComponent<RoomStart>() == null) roomObject.AddComponent<RoomStart>();
    }

    private static void AddToBuildSettings()
    {
        var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        foreach (var s in scenes) if (s.path == ScenePath) return;
        scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
#endif
