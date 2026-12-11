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
///   background   Assets/Art/Levels/TowerRoof*.png (painted by Tools/Tiles/generate_roof_art.py), seen from the
///                front and above (2.5D): a night sky, small drifting clouds, the round castle roof with its ring
///                of battlements, and a front layer (the near wall) drawn over the player
///   collisions   an ellipse of floor to walk on, sizes read from TowerRoof_layout.txt
///   on top       the arrival portal (where the wizard's portal leads), the crown on its dais, and the dragon: a
///                2D image at the top of the roof that you walk up to and press Z, like the wizard boss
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
    private const string FrontPng = "Assets/Art/Levels/TowerRoof_front.png";
    private const string SkyPng = "Assets/Art/Levels/TowerRoof_sky.png";
    private const string CloudFolder = "Assets/Art/Levels/TowerRoof/";
    private const string DragonPng = "Assets/Art/Levels/TowerRoof/dragon.png";
    private const string BossPrefab = "Assets/Prefabs/Enemies/BOSS.prefab";
    private static readonly string[] CloudNames = { "cloud_a", "cloud_b", "cloud_c" };
    private const string LayoutText = "Assets/Art/Levels/TowerRoof_layout.txt";
    private const string CrownPng = "Assets/Art/Levels/TowerRoof/crown_pedestal.png";
    private const string MaterialPath = "Assets/Art/Levels/TowerRoof_Unlit.mat";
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
        ImportSprite(FrontPng, 100f);
        ImportSprite(SkyPng, 100f);
        ImportSprite(DragonPng, 64f);
        foreach (string cloudName in CloudNames) ImportSprite(CloudFolder + cloudName + ".png", 100f);
        ImportSprite(CrownPng, 20f);
        Sprite background = AssetDatabase.LoadAssetAtPath<Sprite>(MapPng);
        Sprite crown = AssetDatabase.LoadAssetAtPath<Sprite>(CrownPng);
        Sprite front = AssetDatabase.LoadAssetAtPath<Sprite>(FrontPng);
        Sprite sky = AssetDatabase.LoadAssetAtPath<Sprite>(SkyPng);
        if (background == null || front == null || sky == null) return "Could not load " + MapPng;

        if (!File.Exists(ScenePath)) AssetDatabase.CopyAsset(SourceScenePath, ScenePath);
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        RemoveOldLevel(scene);

        Layout layout = Layout.Load(LayoutText);
        var map = new GameObject(MapName);
        SpriteRenderer backgroundRenderer = BuildBackground(map.transform, sky, layout, "Sky", -100);
        BuildClouds(map.transform);
        BuildBackground(map.transform, background, layout, "Roof", -50);
        BuildBackground(map.transform, front, layout, "NearWall", 100);
        BuildCollisions(map.transform, layout);
        PlaceScenery(map.transform, crown, AssetDatabase.LoadAssetAtPath<Sprite>(DragonPng), layout);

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

        // Use the default (lit) sprite material like everything else on the roof. The old unlit material
        // (a legacy shader) is drawn in a separate pass by the 2D renderer and ignores the sorting order, which
        // hid the floor behind the sky.
        float scale = layout.mapWidth / background.bounds.size.x;
        visual.transform.localScale = new Vector3(scale, scale, 1f);
        Vector3 center = background.bounds.center;
        visual.transform.localPosition = new Vector3(-center.x * scale, -center.y * scale, 0f);
        return renderer;
    }

    // One collider that is solid everywhere except an ellipse: the part of the floor the player can stand on
    // (the picture's floor, minus the band at the front that the near wall hides). Keeps the player on the roof.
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

    // ------------------------------------------------------------------------------------------ on top

    private static void PlaceScenery(Transform parent, Sprite crown, Sprite dragon, Layout layout)
    {
        // The arrival portal: scenery only (no destination). The wizard's portal leads here.
        var portalObject = new GameObject("ArrivalPortal");
        portalObject.transform.SetParent(parent, false);
        portalObject.transform.position = layout.portal;
        var portalComponent = portalObject.AddComponent<Portal>();
        portalComponent.size = 2.4f;
        portalComponent.sortingOrder = -45;

        // The crown on its dais. It is solid, so it is something to walk around.
        if (crown != null)
        {
            var go = new GameObject("CrownPedestal", typeof(SpriteRenderer), typeof(BoxCollider2D));
            go.transform.SetParent(parent, false);
            go.transform.position = layout.crown;
            go.transform.localScale = Vector3.one * 0.6f;
            var sr = go.GetComponent<SpriteRenderer>();
            sr.sprite = crown;
            sr.sortingOrder = -40;
            var box = go.GetComponent<BoxCollider2D>();
            box.size = new Vector2(3.6f, 0.8f);          // the dais only, in the sprite's own units
            box.offset = new Vector2(0f, -0.9f);
        }

        PlaceDragon(parent, dragon, layout);
        SummitPopulator.Populate(parent);       // the acolytes and the Ember Ward power-up
        SealDragon(parent);
    }

    // The dragon is the wizard boss's setup with a different picture: a 2D image standing at the top of the floor.
    // Walk up to it and press Z to fight. Beating it (LevelBoss) shows the congratulations screen.
    // Its attacks are still the wizard's: swap them on the Monster when the dragon's own attacks exist.
    private static void PlaceDragon(Transform parent, Sprite placeholder, Layout layout)
    {
        // The real dragon (the user's pixel art, with its fire animation and two attacks); the old picture is a fallback.
        const string idlePath = "Assets/Art/Enemies/Dragon/Dragon_Idle.png";
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(idlePath);
        bool real = sprite != null;
        if (!real) sprite = placeholder;
        const float scale = 0.4f;     // the picture has a lot of empty room above the dragon for the fire
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BossPrefab);
        if (prefab == null || sprite == null)
        {
            var rest = new GameObject("DragonRestPoint");
            rest.transform.SetParent(parent, false);
            rest.transform.position = layout.dragonRest;
            Debug.LogWarning("Tower Roof: no dragon placed (missing " + (prefab == null ? BossPrefab : DragonPng) + ").");
            return;
        }

        var dragon = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        dragon.name = "Dragon";
        dragon.transform.SetParent(parent, false);
        // The real picture's pivot is its feet; the placeholder's is its middle, so lift that by half its height.
        float lift = real ? 0f : sprite.bounds.extents.y;
        float s = real ? scale : 1f;
        dragon.transform.localScale = new Vector3(s, s, 1f);
        dragon.transform.position = new Vector3(layout.dragonRest.x, layout.dragonRest.y + lift, 0f);

        var renderer = dragon.GetComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = -10;

        var monster = dragon.GetComponent<Monster>();
        var so = new SerializedObject(monster);
        so.FindProperty("monsterName").stringValue = "Dragon";
        so.FindProperty("battleSprite").objectReferenceValue = sprite;
        so.FindProperty("xpReward").intValue = 1000;
        SerializedProperty attacks = so.FindProperty("attacks");
        attacks.arraySize = 3;
        attacks.GetArrayElementAtIndex(0).objectReferenceValue = SummitPopulator.Attack("DragonSkyfall");
        attacks.GetArrayElementAtIndex(1).objectReferenceValue = SummitPopulator.Attack("DragonFlameRing");
        attacks.GetArrayElementAtIndex(2).objectReferenceValue = SummitPopulator.Attack("DragonBreath");
        so.FindProperty("moneyReward").intValue = 500;
        SetLines(so.FindProperty("normalDialogue"), "* The dragon unfurls its wings above the tower.", "* Smoke curls from the dragon's nostrils.", "* The dragon watches your every move.");
        SetLines(so.FindProperty("lowHealthDialogue"), "* The dragon's wings sag.", "* Its scales are cracked and smoking.", "* The dragon refuses to fall.");
        SetLines(so.FindProperty("defeatedDialogue"), "* The dragon crashes onto the roof.", "* Its fire goes out.");
        so.ApplyModifiedProperties();

        foreach (CharacterStats stats in dragon.GetComponents<CharacterStats>())
        {
            var statsObject = new SerializedObject(stats);
            statsObject.FindProperty("maxHP").intValue = 200;
            statsObject.ApplyModifiedProperties();
        }
        if (dragon.GetComponent<LevelBoss>() == null) dragon.AddComponent<LevelBoss>();

        var interaction = dragon.GetComponent<BattleInteraction>();
        var interactionObject = new SerializedObject(interaction);
        interactionObject.FindProperty("battleManager").objectReferenceValue = Object.FindAnyObjectByType<BattleManager>();
        interactionObject.FindProperty("player").objectReferenceValue = Object.FindAnyObjectByType<Player>();
        interactionObject.FindProperty("monster").objectReferenceValue = monster;
        interactionObject.ApplyModifiedProperties();

        // Press Z within reach of its feet (the wizard's trigger covers a whole room; this one is just the front).
        float feet = real ? 0f : -sprite.bounds.extents.y;
        var reach = dragon.GetComponent<CircleCollider2D>();
        reach.isTrigger = true;
        reach.radius = 3.4f / s;
        reach.offset = new Vector2(0f, feet);
        // A solid body at its feet, so the player stops in front of it instead of walking through.
        foreach (BoxCollider2D old in dragon.GetComponents<BoxCollider2D>()) Object.DestroyImmediate(old);
        var body = dragon.AddComponent<BoxCollider2D>();
        body.size = real ? new Vector2(150f / 32f, 0.9f / s) : new Vector2(sprite.bounds.size.x * 0.5f, 0.9f);
        body.offset = new Vector2(0f, feet + body.size.y * 0.5f);

        if (real)
        {
            // Breathes fire now and then on the roof (the same animation as the battle).
            var fire = dragon.AddComponent<BossFireAnimation>();
            var fireObject = new SerializedObject(fire);
            fireObject.FindProperty("idleSprite").objectReferenceValue = sprite;
            SerializedProperty frames = fireObject.FindProperty("frames");
            var list = new List<Sprite>();
            for (int i = 0; i < 64; i++)
            {
                var frame = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Enemies/Dragon/Dragon_Fire_" + i.ToString("00") + ".png");
                if (frame == null) break;
                list.Add(frame);
            }
            frames.arraySize = list.Count;
            for (int i = 0; i < list.Count; i++) frames.GetArrayElementAtIndex(i).objectReferenceValue = list[i];
            fireObject.FindProperty("loopForPreview").boolValue = true;
            fireObject.FindProperty("secondsBetweenLoops").floatValue = 4f;
            fireObject.ApplyModifiedProperties();
        }
    }

    // The dragon cannot be fought until every other enemy on the roof is defeated.
    private static void SealDragon(Transform parent)
    {
        Transform dragon = parent.Find("Dragon");
        Transform summit = parent.Find("Summit");
        if (dragon == null || summit == null) return;
        Monster[] others = summit.GetComponentsInChildren<Monster>(true);
        if (others.Length == 0) return;

        var seal = dragon.gameObject.GetComponent<DragonSeal>();
        if (seal == null) seal = dragon.gameObject.AddComponent<DragonSeal>();
        var so = new SerializedObject(seal);
        SerializedProperty list = so.FindProperty("requiredEnemies");
        list.arraySize = others.Length;
        for (int i = 0; i < others.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = others[i];
        so.FindProperty("battleManager").objectReferenceValue = Object.FindAnyObjectByType<BattleManager>();
        so.FindProperty("labelFont").objectReferenceValue =
            AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>("Assets/Fonts/ENTIRE GAME FONT.asset");
        so.ApplyModifiedProperties();
    }

    private static void SetLines(SerializedProperty array, params string[] lines)
    {
        array.arraySize = lines.Length;
        for (int i = 0; i < lines.Length; i++) array.GetArrayElementAtIndex(i).stringValue = lines[i];
    }

    // Small clouds drifting past in the sky, behind the tower but in front of the sky picture.
    private static void BuildClouds(Transform parent)
    {
        // x, y, which cloud, speed (negative drifts left)
        float[,] clouds = { { -14f, 7f, 0, 0.35f }, { -3f, 8.4f, 1, 0.2f }, { 13f, 6.2f, 2, 0.28f }, { 15.5f, -1f, 1, -0.22f },
                            { -14.5f, -3.5f, 2, -0.3f }, { 12f, 8.6f, 0, -0.18f }, { -11f, 2.5f, 1, 0.15f } };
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
            var so = new SerializedObject(go.GetComponent<DriftingCloud>());
            so.FindProperty("speed").floatValue = clouds[i, 3];
            so.ApplyModifiedProperties();
        }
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

    // The roof is outdoors: no interior music zone. The boss theme stays, for the dragon.
    private static void ConfigureMusic()
    {
        GameMusic music = Object.FindAnyObjectByType<GameMusic>();
        if (music == null) return;
        var so = new SerializedObject(music);
        so.FindProperty("interiorBackground").objectReferenceValue = null;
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
