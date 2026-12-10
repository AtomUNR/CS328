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
///   background   Assets/Art/Levels/TowerRoof.png (painted by Tools/Tiles/generate_roof_art.py): a round castle
///                roof with a ring of battlements (the stone guards) all the way round
///   collisions   one ring collider that follows the battlements, sizes read from TowerRoof_layout.txt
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
    private const string SkyPng = "Assets/Art/Levels/TowerRoof_sky.png";
    private const string CloudFolder = "Assets/Art/Levels/TowerRoof/";
    private const string LayoutText = "Assets/Art/Levels/TowerRoof_layout.txt";
    private const string CrownPng = "Assets/Art/Levels/TowerRoof/crown_pedestal.png";
    private const string MaterialPath = "Assets/Art/Levels/TowerRoof_Unlit.mat";
    private static readonly string[] CloudNames = { "cloud_a", "cloud_b", "cloud_c" };
    private const string MapName = "TowerRoofMap";

    // Sizes and positions, in world units from the middle of the picture. They are written by
    // generate_roof_art.py into TowerRoof_layout.txt and read back by Layout.Load.
    private sealed class Layout
    {
        public float mapWidth = 34f;
        public Vector2 walkCenter = new Vector2(0f, 1.7f), walkRadii = new Vector2(7.1f, 3.8f);
        public Vector2 portal = new Vector2(0f, -3.9f), crown = new Vector2(0f, 0.3f), dragonRest = new Vector2(0f, 6.7f);

        public static Layout Load(string path)
        {
            var layout = new Layout();
            foreach (string raw in File.ReadAllLines(path))
            {
                string line = raw.Trim();
                int eq = line.IndexOf('=');
                if (line.Length == 0 || line[0] == '#' || eq < 0) continue;
                string key = line.Substring(0, eq).Trim(), value = line.Substring(eq + 1).Trim();
                switch (key)
                {
                    case "map_width": layout.mapWidth = F(value); break;
                    case "walk_center": layout.walkCenter = V(value); break;
                    case "walk_radii": layout.walkRadii = V(value); break;
                    case "portal": layout.portal = V(value); break;
                    case "crown": layout.crown = V(value); break;
                    case "dragon_rest": layout.dragonRest = V(value); break;
                }
            }
            return layout;
        }

        private static float F(string v) { return float.Parse(v, System.Globalization.CultureInfo.InvariantCulture); }
        private static Vector2 V(string v) { string[] p = v.Split(','); return new Vector2(F(p[0]), F(p[1])); }
    }

    [MenuItem("Tools/Battle Tower/Rebuild Tower Roof scene")]
    public static void BuildMenu()
    {
        Debug.Log(Build());
    }

    public static string Build()
    {
        if (!File.Exists(MapPng) || !File.Exists(LayoutText))
            return "Missing the roof picture. Run: py Tools/Tiles/generate_roof_art.py";

        AssetDatabase.Refresh();
        ImportSprite(MapPng, 100f);
        ImportSprite(SkyPng, 100f);
        foreach (string cloudName in CloudNames) ImportSprite(CloudFolder + cloudName + ".png", 100f);
        ImportSprite(CrownPng, 20f);
        Sprite background = AssetDatabase.LoadAssetAtPath<Sprite>(MapPng);
        Sprite crown = AssetDatabase.LoadAssetAtPath<Sprite>(CrownPng);
        Sprite sky = AssetDatabase.LoadAssetAtPath<Sprite>(SkyPng);
        if (background == null || sky == null) return "Could not load " + MapPng;

        if (!File.Exists(ScenePath)) AssetDatabase.CopyAsset(SourceScenePath, ScenePath);
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        RemoveOldLevel(scene);

        Layout layout = Layout.Load(LayoutText);
        var map = new GameObject(MapName);
        SpriteRenderer backgroundRenderer = BuildBackground(map.transform, sky, layout, "Sky", -100);
        BuildBackground(map.transform, background, layout, "Roof", -90);
        BuildClouds(map.transform);
        BuildCollisions(map.transform, layout);
        PlaceScenery(map.transform, crown, layout);

        Vector3 start = layout.portal;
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

    private static SpriteRenderer BuildBackground(Transform parent, Sprite background, Layout layout, string name, int order)
    {
        var visual = new GameObject(name);
        visual.transform.SetParent(parent, false);
        SpriteRenderer renderer = visual.AddComponent<SpriteRenderer>();
        renderer.sprite = background;
        renderer.sortingOrder = order;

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

        float scale = layout.mapWidth / background.bounds.size.x;
        visual.transform.localScale = new Vector3(scale, scale, 1f);
        Vector3 center = background.bounds.center;
        visual.transform.localPosition = new Vector3(-center.x * scale, -center.y * scale, 0f);
        return renderer;
    }

    // One collider that is solid everywhere except an ellipse (a circle here): the roof floor the player can stand
    // on. It keeps the player inside the wall.
    private static void BuildCollisions(Transform parent, Layout layout)
    {
        var holder = new GameObject("Collisions", typeof(PolygonCollider2D));
        holder.transform.SetParent(parent, false);
        var poly = holder.GetComponent<PolygonCollider2D>();
        const int points = 72;
        poly.pathCount = 2;
        float half = layout.mapWidth;
        poly.SetPath(0, new[] { new Vector2(-half, -half), new Vector2(half, -half), new Vector2(half, half), new Vector2(-half, half) });
        var hole = new Vector2[points];
        for (int i = 0; i < points; i++)
        {
            float a = -i * Mathf.PI * 2f / points;               // the opposite direction, so it cuts a hole
            hole[i] = layout.walkCenter + new Vector2(Mathf.Cos(a) * layout.walkRadii.x, Mathf.Sin(a) * layout.walkRadii.y);
        }
        poly.SetPath(1, hole);
    }

    // Small clouds drifting past in the sky, behind the roof but in front of the sky picture.
    private static void BuildClouds(Transform parent)
    {
        // x, y, which cloud, speed (negative drifts left)
        float[,] clouds = { { -14f, 7f, 0, 0.35f }, { -3f, 8.4f, 1, 0.2f }, { 12f, 6.2f, 2, 0.28f }, { 15f, -2f, 1, -0.22f },
                            { -13f, -4.5f, 2, -0.3f }, { 3f, -8f, 0, 0.25f }, { -8f, 2.5f, 1, 0.15f }, { 9f, 9f, 0, -0.18f } };
        var holder = new GameObject("Clouds");
        holder.transform.SetParent(parent, false);
        for (int i = 0; i < clouds.GetLength(0); i++)
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(CloudFolder + CloudNames[(int)clouds[i, 2]] + ".png");
            if (sprite == null) continue;
            var go = new GameObject("Cloud" + i, typeof(SpriteRenderer), typeof(DriftingCloud));
            go.transform.SetParent(holder.transform, false);
            go.transform.position = new Vector3(clouds[i, 0], clouds[i, 1], 0f);
            var sr = go.GetComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = -95;
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material != null) sr.sharedMaterial = material;
            var so = new SerializedObject(go.GetComponent<DriftingCloud>());
            so.FindProperty("speed").floatValue = clouds[i, 3];
            so.ApplyModifiedProperties();
        }
    }

    // ------------------------------------------------------------------------------------------ on top

    private static void PlaceScenery(Transform parent, Sprite crown, Layout layout)
    {
        // The arrival portal: scenery only (no destination). The wizard's portal leads here.
        var portalObject = new GameObject("ArrivalPortal");
        portalObject.transform.SetParent(parent, false);
        portalObject.transform.position = layout.portal;
        portalObject.AddComponent<Portal>().size = 2.4f;

        // The crown on its dais. It is solid, so it is something to walk around.
        if (crown != null)
        {
            var go = new GameObject("CrownPedestal", typeof(SpriteRenderer), typeof(BoxCollider2D));
            go.transform.SetParent(parent, false);
            go.transform.position = layout.crown;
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
        rest.transform.position = layout.dragonRest;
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
