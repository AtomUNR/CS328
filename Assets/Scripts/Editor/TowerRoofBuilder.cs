#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Builds the "Tower Roof" scene the same way First Level is made: one big painted background image, with the
/// collisions and everything else added on top of it.
///
///   background   Assets/Art/Levels/TowerRoof.png (painted by Tools/Tiles/generate_roof_art.py)
///   collisions   box colliders along every '#' tile in Assets/Art/Levels/TowerRoof_collision.txt
///   on top       the arrival portal (where the wizard's portal leads), the crown on its dais, and an empty
///                "DragonRestPoint" where the dragon's feet go (the dragon is not built here)
///
/// The scene starts as a copy of First Level, so the player, camera follow, battle HUD and audio are already
/// wired; the old maps, enemies and traps are removed. First Level itself is never touched.
///
/// Run it from the menu: Tools / Battle Tower / Rebuild Tower Roof scene. It is safe to run again.
/// </summary>
public static class TowerRoofBuilder
{
    public const string ScenePath = "Assets/Scenes/Tower Roof.unity";
    private const string SourceScenePath = "Assets/Scenes/First Level.unity";
    private const string MapPng = "Assets/Art/Levels/TowerRoof.png";
    private const string CollisionText = "Assets/Art/Levels/TowerRoof_collision.txt";
    private const string CrownPng = "Assets/Art/Levels/TowerRoof/crown_pedestal.png";
    private const string MaterialPath = "Assets/Art/Levels/TowerRoof_Unlit.mat";
    private const string MapName = "TowerRoofMap";

    private const float MapWidth = 28f;                 // world units across, like the First Level maps
    private const int Cols = 32, Rows = 18;             // the picture is a 32 x 18 tile layout
    private const float Tile = MapWidth / Cols;

    // Where things are, in tiles from the middle of the picture (x right, y up). Taken from the sketch.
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
        if (!File.Exists(MapPng) || !File.Exists(CollisionText))
            return "Missing the roof picture. Run: py Tools/Tiles/generate_roof_art.py";

        AssetDatabase.Refresh();
        ImportSprite(MapPng, 100f);
        ImportSprite(CrownPng, 20f);
        Sprite background = AssetDatabase.LoadAssetAtPath<Sprite>(MapPng);
        Sprite crown = AssetDatabase.LoadAssetAtPath<Sprite>(CrownPng);
        if (background == null) return "Could not load " + MapPng;

        if (!File.Exists(ScenePath)) AssetDatabase.CopyAsset(SourceScenePath, ScenePath);
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        RemoveOldLevel(scene);

        var map = new GameObject(MapName);
        SpriteRenderer backgroundRenderer = BuildBackground(map.transform, background);
        BuildCollisions(map.transform);
        PlaceScenery(map.transform, crown);

        Vector3 start = World(PortalAt);
        MovePlayer(start);
        ConfigureCamera(backgroundRenderer, start);
        ConfigureMusic();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AddToBuildSettings();
        return "Built " + ScenePath;
    }

    // ------------------------------------------------------------------------------------------ cleanup

    private static void RemoveOldLevel(Scene scene)
    {
        // The painted maps (the exterior and interior prefabs) and the old entrance bits.
        string[] oldNames = { "TowerEntraceTrigger", "Cube", "RoomEntranceRespawn", MapName };
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            string prefabPath = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(root);
            if (System.Array.IndexOf(oldNames, root.name) >= 0 ||
                (!string.IsNullOrEmpty(prefabPath) && prefabPath.StartsWith("Assets/Prefabs/Maps/")))
                Object.DestroyImmediate(root);
        }

        // Every enemy, the boss gate and every trap goes: the roof starts empty.
        foreach (Monster m in Object.FindObjectsByType<Monster>(FindObjectsInactive.Include)) Destroy(m.gameObject);
        foreach (BossBarrier b in Object.FindObjectsByType<BossBarrier>(FindObjectsInactive.Include)) Destroy(b.gameObject);
        foreach (TowerSpikeTrap t in Object.FindObjectsByType<TowerSpikeTrap>(FindObjectsInactive.Include)) Destroy(t.gameObject);
        foreach (FireTrap t in Object.FindObjectsByType<FireTrap>(FindObjectsInactive.Include)) Destroy(t.gameObject);
        foreach (CollapsingFloorTrap t in Object.FindObjectsByType<CollapsingFloorTrap>(FindObjectsInactive.Include)) Destroy(t.gameObject);
        foreach (Portal p in Object.FindObjectsByType<Portal>(FindObjectsInactive.Include)) Destroy(p.gameObject);
    }

    private static void Destroy(GameObject go)
    {
        if (go == null) return;
        if (PrefabUtility.IsPartOfPrefabInstance(go) && !PrefabUtility.IsOutermostPrefabInstanceRoot(go))
        {
            Debug.LogWarning("Tower Roof: could not remove " + go.name + " (part of a prefab).", go);
            return;
        }
        Object.DestroyImmediate(go);
    }

    // ------------------------------------------------------------------------------------------ the map

    private static SpriteRenderer BuildBackground(Transform parent, Sprite background)
    {
        var visual = new GameObject("Background");
        visual.transform.SetParent(parent, false);
        SpriteRenderer renderer = visual.AddComponent<SpriteRenderer>();
        renderer.sprite = background;
        renderer.sortingOrder = -100;

        // The unlit material keeps the picture bright without a 2D light (as the First Level maps do).
        Shader shader = Shader.Find("Sprites/Default");
        if (shader != null)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, MaterialPath);
            }
            renderer.sharedMaterial = material;
        }

        float scale = MapWidth / background.bounds.size.x;
        visual.transform.localScale = new Vector3(scale, scale, 1f);
        Vector3 center = background.bounds.center;
        visual.transform.localPosition = new Vector3(-center.x * scale, -center.y * scale, 0f);
        return renderer;
    }

    // One box collider for each block of '#' tiles in the collision text.
    private static void BuildCollisions(Transform parent)
    {
        string[] lines = File.ReadAllLines(CollisionText);
        var holder = new GameObject("Collisions").transform;
        holder.SetParent(parent, false);

        var open = new Dictionary<(int, int), int>();     // (first col, last col) -> index in rects, for the row above
        var rects = new List<RectInt>();
        for (int row = 0; row < Rows && row < lines.Length; row++)
        {
            var runs = new List<(int, int)>();
            string line = lines[row];
            for (int x = 0; x < Cols && x < line.Length; x++)
            {
                if (line[x] != '#') continue;
                int start = x;
                while (x + 1 < line.Length && x + 1 < Cols && line[x + 1] == '#') x++;
                runs.Add((start, x));
            }
            var nextOpen = new Dictionary<(int, int), int>();
            foreach ((int, int) run in runs)
            {
                if (open.TryGetValue(run, out int index))
                {
                    RectInt r = rects[index];
                    rects[index] = new RectInt(r.x, r.y, r.width, r.height + 1);   // same columns as the row above: grow it
                    nextOpen[run] = index;
                }
                else
                {
                    rects.Add(new RectInt(run.Item1, row, run.Item2 - run.Item1 + 1, 1));
                    nextOpen[run] = rects.Count - 1;
                }
            }
            open = nextOpen;
        }

        foreach (RectInt r in rects)
        {
            var go = new GameObject($"Wall_{r.x}_{r.y}", typeof(BoxCollider2D));
            go.transform.SetParent(holder, false);
            go.transform.localPosition = World(new Vector2(r.x + r.width * 0.5f - Cols * 0.5f, Rows * 0.5f - (r.y + r.height * 0.5f)));
            go.GetComponent<BoxCollider2D>().size = new Vector2(r.width * Tile, r.height * Tile);
        }
    }

    // ------------------------------------------------------------------------------------------ on top

    private static void PlaceScenery(Transform parent, Sprite crown)
    {
        // The arrival portal: scenery only (no destination). The wizard's portal leads here.
        var portalObject = new GameObject("ArrivalPortal");
        portalObject.transform.SetParent(parent, false);
        portalObject.transform.position = World(PortalAt);
        portalObject.AddComponent<Portal>().size = 2.4f;

        // The crown on its dais. It is solid, so it is something to walk around.
        if (crown != null)
        {
            var go = new GameObject("CrownPedestal", typeof(SpriteRenderer), typeof(BoxCollider2D));
            go.transform.SetParent(parent, false);
            go.transform.position = World(CrownAt);
            go.transform.localScale = Vector3.one * 0.6f;
            var sr = go.GetComponent<SpriteRenderer>();
            sr.sprite = crown;
            sr.sortingOrder = -60;
            var box = go.GetComponent<BoxCollider2D>();
            box.size = new Vector2(3.6f, 0.8f);          // the dais only, in the sprite's own units
            box.offset = new Vector2(0f, -0.9f);
        }

        // Where the dragon's feet rest. The dragon itself is not part of this scene yet: put it here, with
        // a LevelBoss component so beating it shows the congratulations screen.
        var rest = new GameObject("DragonRestPoint");
        rest.transform.SetParent(parent, false);
        rest.transform.position = World(DragonRestAt);
    }

    // ------------------------------------------------------------------------------------------ player / camera / music

    private static void MovePlayer(Vector3 start)
    {
        Player player = Object.FindAnyObjectByType<Player>();
        if (player == null) return;
        Rigidbody2D body = player.GetComponent<Rigidbody2D>();
        player.transform.position = new Vector3(start.x, start.y, player.transform.position.z);
        if (body != null) body.position = start;
    }

    private static void ConfigureCamera(SpriteRenderer background, Vector3 start)
    {
        Camera cam = Camera.main;
        var follow = cam.GetComponent<CameraFollow>();
        if (follow == null) follow = cam.gameObject.AddComponent<CameraFollow>();
        var so = new SerializedObject(follow);
        so.FindProperty("mapBackground").objectReferenceValue = background;
        Player player = Object.FindAnyObjectByType<Player>();
        if (player != null) so.FindProperty("target").objectReferenceValue = player.transform;
        so.ApplyModifiedProperties();
        cam.transform.position = new Vector3(start.x, start.y, cam.transform.position.z);
    }

    // The roof is outdoors, and the dragon is not here yet: no interior music zone, no boss theme.
    private static void ConfigureMusic()
    {
        GameMusic music = Object.FindAnyObjectByType<GameMusic>();
        if (music == null) return;
        var so = new SerializedObject(music);
        so.FindProperty("interiorBackground").objectReferenceValue = null;
        so.FindProperty("boss").objectReferenceValue = null;
        so.ApplyModifiedProperties();
    }

    // ------------------------------------------------------------------------------------------ helpers

    private static Vector3 World(Vector2 tilesFromMiddle)
    {
        return new Vector3(tilesFromMiddle.x * Tile, tilesFromMiddle.y * Tile, 0f);
    }

    private static void ImportSprite(string path, float pixelsPerUnit)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) return;
        if (importer.textureType == TextureImporterType.Sprite && importer.spritePixelsPerUnit == pixelsPerUnit &&
            importer.filterMode == FilterMode.Point) return;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = pixelsPerUnit;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.maxTextureSize = 2048;
        importer.SaveAndReimport();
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
