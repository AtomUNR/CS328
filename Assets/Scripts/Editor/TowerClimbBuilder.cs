#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

/// <summary>
/// Builds the "Tower Climb" scene: a chain of small rooms (stage-in-a-void) from the tower entrance up to the
/// dragon. The scene starts as a copy of First Level so the player, battle HUD, audio and music are already
/// wired; the old level geometry is removed and rooms are generated from the table below.
///
/// Run it from the menu: Tools / Battle Tower / Rebuild Tower Climb scene. It is safe to run again: it
/// rebuilds the rooms from this table.
/// </summary>
public static class TowerClimbBuilder
{
    public const string ScenePath = "Assets/Scenes/Tower Climb.unity";
    private const string SourceScenePath = "Assets/Scenes/First Level.unity";
    private const string TileFolder = "Assets/Art/Tiles";
    private static readonly string[] Biomes = { "exterior", "interior", "summit", "rest" };
    private static readonly string[] TileNames = { "floor_a", "floor_b", "wall", "wall_top", "door", "stairs", "pit" };

    public enum Side { Left, Right, Top, Bottom }

    public sealed class RoomSpec
    {
        public string id, name, biome;
        public int w, h;
        public RoomCameraMode cam;
        public bool interior;
        public Vector2 center;
        public Room room;
        public Transform root;
    }

    private sealed class Link
    {
        public string a, b;
        public Side sideA, sideB;
        public int offA, offB;
        public bool stairs;
    }

    // --------------------------------------------------------------------------------------------------
    // The level, as data. Sizes are in tiles (1 tile = 1 unit) and include the walls. Locked rooms are
    // small enough to fit one screen (the camera shows 18 tiles tall, about 32 wide at 16:9).
    // --------------------------------------------------------------------------------------------------
    private static List<RoomSpec> roomsOverride;
    private static List<Link> linksOverride;

    public static List<RoomSpec> Rooms()
    {
        if (roomsOverride != null) return roomsOverride;
        var list = new List<RoomSpec>
        {
            Spec("approach", "Gate Path", "exterior", 64, 14, RoomCameraMode.ScrollHorizontal, false),
            Spec("courtyard", "Tower Courtyard", "exterior", 26, 16, RoomCameraMode.Locked, false),
            Spec("hall", "Entry Hall", "interior", 24, 14, RoomCameraMode.Locked, true),
            Spec("spikes", "Spike Corridor", "interior", 56, 12, RoomCameraMode.ScrollHorizontal, true),
            Spec("stairs1", "First Stairway", "interior", 14, 40, RoomCameraMode.ScrollVertical, true),
            Spec("sentinel", "Shield Hall", "interior", 48, 14, RoomCameraMode.ScrollHorizontal, true),
            Spec("fire", "Fire Gallery", "interior", 56, 12, RoomCameraMode.ScrollHorizontal, true),
            Spec("stairs2", "Second Stairway", "interior", 14, 40, RoomCameraMode.ScrollVertical, true),
            Spec("cracked", "Cracked Walkway", "summit", 24, 14, RoomCameraMode.Locked, true),
            Spec("bomb", "Bomb Chamber", "summit", 24, 16, RoomCameraMode.Locked, true),
            Spec("wizard", "Wizard Hall", "summit", 26, 16, RoomCameraMode.Locked, true),
            Spec("landing", "Dragon Landing", "summit", 16, 10, RoomCameraMode.Locked, true),
            Spec("dragon", "Dragon Room", "summit", 28, 16, RoomCameraMode.Locked, true),
        };
        for (int i = 0; i < list.Count; i++) list[i].center = new Vector2(i * 100f, 0f);   // far apart: rooms never overlap
        return list;
    }

    private static RoomSpec Spec(string id, string name, string biome, int w, int h, RoomCameraMode cam, bool interior)
    {
        return new RoomSpec { id = id, name = name, biome = biome, w = w, h = h, cam = cam, interior = interior };
    }

    private static List<Link> Links()
    {
        if (linksOverride != null) return linksOverride;
        return new List<Link>
        {
            L("approach", Side.Right, "courtyard", Side.Left, false),
            L("courtyard", Side.Top, "hall", Side.Bottom, false),     // the tower door; the Tower Guardian stands in front of it
            L("hall", Side.Right, "spikes", Side.Left, false),
            L("spikes", Side.Right, "stairs1", Side.Bottom, true),
            L("stairs1", Side.Top, "sentinel", Side.Left, true),
            L("sentinel", Side.Right, "fire", Side.Left, false),
            L("fire", Side.Right, "stairs2", Side.Bottom, true),
            L("stairs2", Side.Top, "cracked", Side.Left, true),
            L("cracked", Side.Right, "bomb", Side.Left, false),
            L("bomb", Side.Right, "wizard", Side.Left, false),
            L("wizard", Side.Right, "landing", Side.Left, false),
            L("landing", Side.Right, "dragon", Side.Left, false),
        };
    }

    private static Link L(string a, Side sa, string b, Side sb, bool stairs)
    {
        return new Link { a = a, sideA = sa, b = b, sideB = sb, stairs = stairs };
    }

    // --------------------------------------------------------------------------------------------------

    [MenuItem("Tools/Battle Tower/Rebuild Tower Climb scene")]
    public static void BuildMenu()
    {
        Build();
    }

    public static string Build()
    {
        EnsureTiles();

        if (!File.Exists(ScenePath))
            AssetDatabase.CopyAsset(SourceScenePath, ScenePath);   // First Level itself is never touched
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        RemoveOldLevel(scene);
        Dictionary<string, RoomSpec> built = BuildRooms();
        LinkRooms(built);
        ConfigureCameraAndPlayer(built);
        TowerClimbPopulator.Populate(built);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AddToBuildSettings();
        return "Built " + built.Count + " rooms in " + ScenePath;
    }

    // ------------------------------------------------------------------------------------------ level 2

    public const string RestScenePath = "Assets/Scenes/Rest Area.unity";

    [MenuItem("Tools/Battle Tower/Rebuild Rest Area scene")]
    public static void BuildRestMenu() { BuildRestArea(); }

    // Level 2: one quiet room with a shopkeeper and a healing spring. Enemies and hazards are removed.
    public static string BuildRestArea()
    {
        EnsureTiles();
        if (!File.Exists(RestScenePath))
        {
            if (!File.Exists(ScenePath)) Build();
            AssetDatabase.CopyAsset(ScenePath, RestScenePath);
        }
        Scene scene = EditorSceneManager.OpenScene(RestScenePath, OpenSceneMode.Single);
        RemoveOldLevel(scene);
        foreach (Monster m in Object.FindObjectsByType<Monster>(FindObjectsInactive.Include)) Object.DestroyImmediate(m.gameObject);
        foreach (TowerSpikeTrap t in Object.FindObjectsByType<TowerSpikeTrap>(FindObjectsInactive.Include)) Object.DestroyImmediate(t.gameObject);
        foreach (FireTrap t in Object.FindObjectsByType<FireTrap>(FindObjectsInactive.Include)) Object.DestroyImmediate(t.gameObject);
        foreach (CollapsingFloorTrap t in Object.FindObjectsByType<CollapsingFloorTrap>(FindObjectsInactive.Include)) Object.DestroyImmediate(t.gameObject);

        roomsOverride = new List<RoomSpec> { Spec("shop", "Rest Area", "rest", 28, 16, RoomCameraMode.Locked, false) };
        roomsOverride[0].center = Vector2.zero;
        linksOverride = new List<Link>();
        try
        {
            Dictionary<string, RoomSpec> built = BuildRooms();
            ConfigureCameraAndPlayer(built);
            RestAreaPopulator.Populate(built["shop"]);
        }
        finally { roomsOverride = null; linksOverride = null; }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        bool has = false;
        foreach (var s in scenes) if (s.path == RestScenePath) has = true;
        if (!has) { scenes.Add(new EditorBuildSettingsScene(RestScenePath, true)); EditorBuildSettings.scenes = scenes.ToArray(); }
        return "Built " + RestScenePath;
    }

    // ------------------------------------------------------------------------------------------ tiles

    public static Dictionary<string, Dictionary<string, Tile>> EnsureTiles()
    {
        var result = new Dictionary<string, Dictionary<string, Tile>>();
        AssetDatabase.Refresh();
        foreach (string biome in Biomes)
        {
            var set = new Dictionary<string, Tile>();
            foreach (string tileName in TileNames)
            {
                string png = $"{TileFolder}/{biome}/{tileName}.png";
                if (!File.Exists(png)) continue;
                var importer = (TextureImporter)AssetImporter.GetAtPath(png);
                if (importer != null && (importer.textureType != TextureImporterType.Sprite || importer.spritePixelsPerUnit != 20f || importer.filterMode != FilterMode.Point))
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.spritePixelsPerUnit = 20f;
                    importer.filterMode = FilterMode.Point;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.mipmapEnabled = false;
                    importer.SaveAndReimport();
                }
                string assetPath = $"{TileFolder}/{biome}/{tileName}.asset";
                var tile = AssetDatabase.LoadAssetAtPath<Tile>(assetPath);
                if (tile == null)
                {
                    tile = ScriptableObject.CreateInstance<Tile>();
                    AssetDatabase.CreateAsset(tile, assetPath);
                }
                tile.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(png);
                tile.colliderType = tileName.StartsWith("wall") ? Tile.ColliderType.Grid : Tile.ColliderType.None;
                EditorUtility.SetDirty(tile);
                set[tileName] = tile;
            }
            result[biome] = set;
        }
        AssetDatabase.SaveAssets();
        return result;
    }

    // ------------------------------------------------------------------------------------------ scene cleanup

    internal static void RemoveOldLevel(Scene scene)
    {
        string[] old = { "TowerExteriorMap", "TowerInteriorMap", "TowerEntraceTrigger", "Cube", "RoomEntranceRespawn", "Rooms" };
        foreach (GameObject root in scene.GetRootGameObjects())
            if (System.Array.IndexOf(old, root.name) >= 0) Object.DestroyImmediate(root);

        // The boss barrier idea is gone: remove it from every monster in this scene.
        foreach (BossBarrier barrier in Object.FindObjectsByType<BossBarrier>(FindObjectsInactive.Include))
            Object.DestroyImmediate(barrier);

        // Camera: replace the painted-map follow camera with the room camera.
        Camera cam = Camera.main;
        var follow = cam.GetComponent<CameraFollow>();
        if (follow != null) Object.DestroyImmediate(follow);
        if (cam.GetComponent<RoomCamera>() == null) cam.gameObject.AddComponent<RoomCamera>();
        cam.orthographic = true;
        cam.orthographicSize = 9f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
    }

    // ------------------------------------------------------------------------------------------ rooms

    private static Dictionary<string, RoomSpec> BuildRooms()
    {
        var tiles = EnsureTiles();
        var gridObject = new GameObject("Rooms", typeof(Grid));
        gridObject.GetComponent<Grid>().cellSize = Vector3.one;

        var built = new Dictionary<string, RoomSpec>();
        foreach (RoomSpec spec in Rooms())
        {
            var roomObject = new GameObject($"Room_{spec.id}");
            roomObject.transform.SetParent(gridObject.transform, false);
            roomObject.transform.position = new Vector3(spec.center.x, spec.center.y, 0f);
            spec.root = roomObject.transform;

            var room = roomObject.AddComponent<Room>();
            room.cameraMode = spec.cam;
            room.size = new Vector2(spec.w, spec.h);
            room.isInterior = spec.interior;
            room.displayName = spec.name;
            spec.room = room;

            Vector3 origin = new Vector3(spec.center.x - spec.w / 2f, spec.center.y - spec.h / 2f, 0f);
            Tilemap floor = NewTilemap(roomObject.transform, "Floor", origin, -100, false);
            Tilemap walls = NewTilemap(roomObject.transform, "Walls", origin, -90, true);
            Dictionary<string, Tile> set = tiles[spec.biome];

            for (int x = 0; x < spec.w; x++)
            {
                for (int y = 0; y < spec.h; y++)
                {
                    var cell = new Vector3Int(x, y, 0);
                    bool wall = x == 0 || x == spec.w - 1 || y == 0 || y >= spec.h - 2;
                    if (wall)
                        walls.SetTile(cell, y == spec.h - 1 ? set["wall_top"] : set["wall"]);
                    else
                        floor.SetTile(cell, ((x * 7 + y * 13) % 5 == 0) ? set["floor_b"] : set["floor_a"]);
                }
            }

            new GameObject("Spawns").transform.SetParent(roomObject.transform, false);
            new GameObject("Doors").transform.SetParent(roomObject.transform, false);
            new GameObject("Content").transform.SetParent(roomObject.transform, false);
            built[spec.id] = spec;
        }
        return built;
    }

    internal static Tilemap NewTilemap(Transform parent, string name, Vector3 worldOrigin, int sortingOrder, bool solid)
    {
        var go = new GameObject(name, typeof(Tilemap), typeof(TilemapRenderer));
        go.transform.SetParent(parent, false);
        go.transform.position = worldOrigin;
        go.GetComponent<TilemapRenderer>().sortingOrder = sortingOrder;
        if (solid)
        {
            var body = go.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Static;
            var tileCollider = go.AddComponent<TilemapCollider2D>();
            var composite = go.AddComponent<CompositeCollider2D>();
            tileCollider.compositeOperation = Collider2D.CompositeOperation.Merge;
            composite.geometryType = CompositeCollider2D.GeometryType.Polygons;
        }
        return go.GetComponent<Tilemap>();
    }

    // ------------------------------------------------------------------------------------------ doors

    private static void LinkRooms(Dictionary<string, RoomSpec> built)
    {
        var tiles = EnsureTiles();
        foreach (Link link in Links())
        {
            RoomSpec a = built[link.a], b = built[link.b];
            MakeDoor(a, link.sideA, link.offA, b, link.stairs, tiles);
            MakeDoor(b, link.sideB, link.offB, a, link.stairs, tiles);
        }
    }

    // Opens a 2-tile gap in this room's wall, drops a door trigger in it, and adds the spawn point used when
    // arriving from the other room.
    private static void MakeDoor(RoomSpec room, Side side, int offset, RoomSpec target, bool stairs, Dictionary<string, Dictionary<string, Tile>> tiles)
    {
        Transform floorT = room.root.Find("Floor");
        Tilemap floor = floorT.GetComponent<Tilemap>();
        Tilemap walls = room.root.Find("Walls").GetComponent<Tilemap>();
        Tile doorTile = tiles[room.biome][stairs ? "stairs" : "door"];

        bool vertical = side == Side.Left || side == Side.Right;
        int n = vertical ? room.h : room.w;
        int c = n / 2 + offset;                       // gap cells are c-1 and c along the wall
        var cells = new List<Vector3Int>();
        for (int k = c - 1; k <= c; k++)
        {
            switch (side)
            {
                case Side.Left: cells.Add(new Vector3Int(0, k, 0)); break;
                case Side.Right: cells.Add(new Vector3Int(room.w - 1, k, 0)); break;
                case Side.Bottom: cells.Add(new Vector3Int(k, 0, 0)); break;
                case Side.Top:
                    cells.Add(new Vector3Int(k, room.h - 2, 0));
                    cells.Add(new Vector3Int(k, room.h - 1, 0));
                    break;
            }
        }
        foreach (Vector3Int cell in cells)
        {
            walls.SetTile(cell, null);
            floor.SetTile(cell, doorTile);
        }

        Vector3 origin = new Vector3(room.center.x - room.w / 2f, room.center.y - room.h / 2f, 0f);
        Vector3 gapCenter, gapSize, spawnPos;
        switch (side)
        {
            case Side.Left:
                gapCenter = origin + new Vector3(0.5f, c, 0f); gapSize = new Vector2(1f, 2f);
                spawnPos = origin + new Vector3(2.5f, c, 0f); break;
            case Side.Right:
                gapCenter = origin + new Vector3(room.w - 0.5f, c, 0f); gapSize = new Vector2(1f, 2f);
                spawnPos = origin + new Vector3(room.w - 2.5f, c, 0f); break;
            case Side.Bottom:
                gapCenter = origin + new Vector3(c, 0.5f, 0f); gapSize = new Vector2(2f, 1f);
                spawnPos = origin + new Vector3(c, 2.5f, 0f); break;
            default: // Top: two rows tall
                gapCenter = origin + new Vector3(c, room.h - 1f, 0f); gapSize = new Vector2(2f, 2f);
                spawnPos = origin + new Vector3(c, room.h - 4.5f, 0f); break;
        }

        var door = new GameObject("Door_to_" + target.id, typeof(BoxCollider2D), typeof(RoomDoor));
        door.transform.SetParent(room.root.Find("Doors"), false);
        door.transform.position = gapCenter;
        door.GetComponent<BoxCollider2D>().size = gapSize;
        var doorComponent = door.GetComponent<RoomDoor>();
        doorComponent.targetRoom = target.room;
        doorComponent.targetSpawn = "From_" + room.id;     // the spawn that lives in the TARGET room

        var spawn = new GameObject("From_" + target.id).transform;
        spawn.SetParent(room.root.Find("Spawns"), false);
        spawn.position = spawnPos;
    }

    // ------------------------------------------------------------------------------------------ player / camera

    private static void ConfigureCameraAndPlayer(Dictionary<string, RoomSpec> built)
    {
        RoomSpec start = built.ContainsKey("approach") ? built["approach"] : built["shop"];
        Transform spawn = new GameObject("Start").transform;
        spawn.SetParent(start.root.Find("Spawns"), false);
        spawn.position = new Vector3(start.center.x - start.w / 2f + 4f, start.center.y, 0f);

        Player player = Object.FindAnyObjectByType<Player>();
        if (player != null)
        {
            Rigidbody2D body = player.GetComponent<Rigidbody2D>();
            player.transform.position = spawn.position;
            if (body != null) body.position = spawn.position;
        }

        Camera cam = Camera.main;
        var roomCamera = cam.GetComponent<RoomCamera>();
        if (roomCamera != null && player != null)
        {
            var so = new SerializedObject(roomCamera);
            so.FindProperty("target").objectReferenceValue = player.transform;
            so.ApplyModifiedProperties();
        }
        cam.transform.position = new Vector3(spawn.position.x, spawn.position.y, -10f);

        // Which room does the game start in? A tiny helper does it on play.
        var starter = start.root.GetComponent<RoomStart>();
        if (starter == null) start.root.gameObject.AddComponent<RoomStart>();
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
