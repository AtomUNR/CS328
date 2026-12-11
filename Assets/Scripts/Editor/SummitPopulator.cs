#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Everything new in the Tower Summit (the Tower Roof level), built from menu items so nothing runs on its own:
///
///   3 enemies   Gale Acolyte (wind push), Echo Acolyte (your own past path attacks you), Frost Acolyte (ice slows you)
///   3 hazards   Gust Vent (shoves you), Storm Rod (lightning hits where you WERE), Gravity Well (pulls you in)
///   1 boss      the Dragon, with Skyfall (locking fire rings) and Ring of Flame (closing ring with a turning gap)
///   1 power-up  Ember Ward: a shield that blocks the next hits
///
/// Menu: Tools / Battle Tower / Summit / Create attacks and import art. Tower Roof's builder calls
/// <see cref="Populate"/> to place all of it on the roof.
/// </summary>
public static class SummitPopulator
{
    private const string EnemyArt = "Assets/Art/Enemies/Summit/";
    private const string HazardArt = "Assets/Art/Hazards/Summit/";
    private const string ItemArt = "Assets/Art/Items/";
    private const string DataFolder = "Assets/Data/Enemies/Summit";
    private const string AttackPrefabFolder = "Assets/Prefabs/Attacks";
    private const string HazardPrefabFolder = "Assets/Prefabs/Hazards";
    private const string BossPrefab = "Assets/Prefabs/Enemies/BOSS.prefab";

    [MenuItem("Tools/Battle Tower/Summit/Create attacks and import art")]
    public static void SetupMenu()
    {
        Setup();
        Debug.Log("Summit art imported and attacks created. Next: Tools / Battle Tower / Rebuild Tower Roof scene.");
    }

    public static void Setup()
    {
        foreach (string file in new[] { "Gale_Acolyte", "Echo_Acolyte", "Frost_Acolyte" }) ImportSprite(EnemyArt + file + ".png");
        foreach (string file in new[] { "GustVent", "StormRod", "GravityWell" }) ImportSprite(HazardArt + file + ".png");
        ImportSprite(ItemArt + "EmberWard.png");
        ImportSprite(ItemArt + "WardRing.png");
        ImportSprite(ItemArt + "ManaPotion.png");
        MakeManaPotion();

        Directory.CreateDirectory(DataFolder);
        MakeAttack<GaleCrosswindPattern>("GaleCrosswind", "Crosswind", 0.8f, 22f, 2);
        MakeAttack<EchoTrailPattern>("EchoAfterimage", "Afterimage", 0.8f, 16f, 2);
        MakeAttack<FrostfieldPattern>("FrostfieldAttack", "Frostfield", 0.8f, 20f, 2);
        MakeAttack<DeepFreezePattern>("DeepFreezeAttack", "Deep Freeze", 0.8f, 18f, 2);
        MakeAttack<WhiteoutPattern>("WhiteoutAttack", "Whiteout", 0.8f, 18f, 2);
        MakeAttack<IceSpikesPattern>("IceSpikesAttack", "Ice Spikes", 0.8f, 16f, 2);
        DragonAttackSetup.CreateAttacks();
        AssetDatabase.SaveAssets();
    }

    public static EnemyAttackData Attack(string fileName)
    {
        string path = DataFolder + "/" + fileName + ".asset";
        if (!File.Exists(path)) path = "Assets/Data/Enemies/Dragon/" + fileName + ".asset";
        return AssetDatabase.LoadAssetAtPath<EnemyAttackData>(path);
    }

    // ------------------------------------------------------------------------------------------ placing it all

    public static void Populate(Transform parent)
    {
        Setup();
        var player = Object.FindAnyObjectByType<Player>();
        // The scene's player is only a placeholder square while editing (its real art is set at runtime),
        // so size acolytes from the player's real in-game visible height: about 2.25 world units.
        float personHeight = 2.25f;

        var holder = new GameObject("Summit");
        holder.transform.SetParent(parent, false);

        // Enemies: stand on their spot and press Z, like every other monster.
        PlaceAcolyte(holder.transform, "Gale Acolyte", EnemyArt + "Gale_Acolyte.png", new Vector2(-6.8f, 2.8f), personHeight * 1.25f,
            "GaleCrosswind", 40, 70, 35,
            "* The Gale Acolyte's cloak snaps in a wind you cannot feel.", "* Feathers of wind spin around the Acolyte.",
            "* The Acolyte sags as the wind dies.", "* The wind goes quiet.");
        PlaceAcolyte(holder.transform, "Echo Acolyte", EnemyArt + "Echo_Acolyte.png", new Vector2(7.0f, 0.6f), personHeight * 1.25f,
            "EchoAfterimage", 45, 80, 40,
            "* A second Acolyte stands a step behind the first.", "* You are sure it moved a moment after you did.",
            "* The afterimage flickers and thins.", "* The echo fades out.");
        PlaceAcolyte(holder.transform, "Frost Acolyte", EnemyArt + "Frost_Acolyte.png", new Vector2(-7.0f, -0.3f), personHeight * 1.25f,
            "FrostfieldAttack,DeepFreezeAttack,WhiteoutAttack,IceSpikesAttack", 50, 90, 45,
            "* Frost creeps over the stones around the Acolyte.", "* The Acolyte's breath hangs in the air.",
            "* Ice cracks along the Acolyte's cloak.", "* The frost melts away.");

        // Layout: the player arrives at the portal (0,-0.7) at the bottom and the dragon waits at the top (0,5).
        PlaceLightning(holder.transform);
    }

    [MenuItem("Tools/Battle Tower/Summit/Install Roof Lightning")]
    public static void InstallLightning()
    {
        if (!UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(TowerRoofBuilder.ScenePath);
        var summit = GameObject.Find("Summit");
        if (summit == null)
            throw new System.InvalidOperationException("Tower Roof is missing the Summit object.");

        PlaceLightning(summit.transform);
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
        Debug.Log("Installed random lightning on Tower Roof.");
    }

    private static void PlaceLightning(Transform parent)
    {
        if (parent.GetComponentInChildren<RoofLightning>() != null) return;

        var lightning = new GameObject("Roof Lightning", typeof(RoofLightning));
        lightning.transform.SetParent(parent, false);
    }

    private static void PlaceAcolyte(Transform parent, string displayName, string spritePath, Vector2 feet, float worldHeight,
        string attackFile, int hp, int xp, int money, string line1, string line2, string lowLine, string defeatedLine)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BossPrefab);
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
        if (prefab == null || sprite == null)
        {
            Debug.LogWarning("Summit: could not place " + displayName + " (missing " + (prefab == null ? BossPrefab : spritePath) + ").");
            return;
        }

        var enemy = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        enemy.name = displayName;
        enemy.transform.SetParent(parent, false);
        float scale = worldHeight / sprite.bounds.size.y;
        enemy.transform.localScale = new Vector3(scale, scale, 1f);
        // The picture's pivot is its middle: lift it so its feet are on the spot.
        enemy.transform.position = new Vector3(feet.x, feet.y + sprite.bounds.extents.y * scale, 0f);

        var renderer = enemy.GetComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = -10;

        var monster = enemy.GetComponent<Monster>();
        var so = new SerializedObject(monster);
        so.FindProperty("monsterName").stringValue = displayName;
        so.FindProperty("battleSprite").objectReferenceValue = sprite;
        so.FindProperty("xpReward").intValue = xp;
        so.FindProperty("moneyReward").intValue = money;
        SetLines(so.FindProperty("normalDialogue"), line1, line2);
        SetLines(so.FindProperty("lowHealthDialogue"), lowLine);
        SetLines(so.FindProperty("defeatedDialogue"), defeatedLine);
        SerializedProperty attacks = so.FindProperty("attacks");
        string[] files = attackFile.Split(',');
        attacks.arraySize = files.Length;
        for (int i = 0; i < files.Length; i++) attacks.GetArrayElementAtIndex(i).objectReferenceValue = Attack(files[i]);
        so.ApplyModifiedProperties();

        foreach (CharacterStats stats in enemy.GetComponents<CharacterStats>())
        {
            var statsObject = new SerializedObject(stats);
            statsObject.FindProperty("maxHP").intValue = hp;
            statsObject.ApplyModifiedProperties();
        }

        var interaction = enemy.GetComponent<BattleInteraction>();
        var interactionObject = new SerializedObject(interaction);
        interactionObject.FindProperty("battleManager").objectReferenceValue = Object.FindAnyObjectByType<BattleManager>();
        interactionObject.FindProperty("player").objectReferenceValue = Object.FindAnyObjectByType<Player>();
        interactionObject.FindProperty("monster").objectReferenceValue = monster;
        interactionObject.ApplyModifiedProperties();

        // Reach and a solid body, in world units (the object is scaled, so divide).
        float feetLocal = -sprite.bounds.extents.y;
        var reach = enemy.GetComponent<CircleCollider2D>();
        reach.isTrigger = true;
        reach.radius = 2.2f / scale;
        reach.offset = new Vector2(0f, feetLocal);
        foreach (BoxCollider2D old in enemy.GetComponents<BoxCollider2D>()) Object.DestroyImmediate(old);
        var body = enemy.AddComponent<BoxCollider2D>();
        body.size = new Vector2(sprite.bounds.size.x * 0.4f, 0.5f / scale);
        body.offset = new Vector2(0f, feetLocal + 0.25f / scale);
    }

    private static void MakeHazard<T>(Transform parent, string name, string spritePath, Vector2 position, float angle,
        float artScale, Vector2? solidBase, params (string field, float value)[] settings) where T : Component
    {
        Directory.CreateDirectory(HazardPrefabFolder);
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
        var root = new GameObject(name);
        root.AddComponent<T>();
        var art = new GameObject("Art", typeof(SpriteRenderer));
        art.transform.SetParent(root.transform, false);
        art.transform.localScale = Vector3.one * artScale;
        // The vent picture's chevrons point left but it blows along its right side: turn the picture round.
        if (typeof(T) == typeof(GustVent)) art.transform.localRotation = Quaternion.Euler(0f, 0f, 180f);
        var renderer = art.GetComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = typeof(T) == typeof(StormRod) ? -9 : -40;
        if (solidBase.HasValue)
        {
            // Solid base only (a pole you can walk behind), at the bottom of the picture.
            var box = root.AddComponent<BoxCollider2D>();
            box.size = solidBase.Value;
            box.offset = new Vector2(0f, sprite != null ? -sprite.bounds.extents.y * artScale + solidBase.Value.y * 0.5f : 0f);
        }
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, HazardPrefabFolder + "/" + name + ".prefab");
        Object.DestroyImmediate(root);

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        instance.transform.SetParent(parent, false);
        instance.transform.position = new Vector3(position.x, position.y, 0f);
        instance.transform.rotation = Quaternion.Euler(0f, 0f, angle);
        if (settings.Length > 0)
        {
            var so = new SerializedObject(instance.GetComponent<T>());
            foreach (var (field, value) in settings)
            {
                SerializedProperty property = so.FindProperty(field);
                if (property != null) property.floatValue = value;
            }
            so.ApplyModifiedProperties();
        }
    }

    private const string ManaPotionPath = "Assets/Data/Items/(ITEM) Mana Potion.asset";

    public static ItemData ManaPotion()
    {
        return AssetDatabase.LoadAssetAtPath<ItemData>(ManaPotionPath);
    }

    // The Mana Potion: an ordinary item (battle item menu and the exploration inventory both understand RestoreMP).
    private static void MakeManaPotion()
    {
        Directory.CreateDirectory("Assets/Data/Items");
        var item = ManaPotion();
        if (item == null)
        {
            item = ScriptableObject.CreateInstance<ItemData>();
            AssetDatabase.CreateAsset(item, ManaPotionPath);
        }
        var so = new SerializedObject(item);
        so.FindProperty("itemName").stringValue = "Mana Potion";
        so.FindProperty("description").stringValue = "Restores 10 MP.";
        so.FindProperty("icon").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(ItemArt + "ManaPotion.png");
        so.FindProperty("effect").enumValueIndex = (int)ItemEffect.RestoreMP;
        so.FindProperty("restoreAmount").intValue = 10;
        so.FindProperty("dodgeSpeedMultiplier").floatValue = 1f;
        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(item);
    }

    private static void PlaceWard(Transform parent, Vector2 position)
    {
        Directory.CreateDirectory(HazardPrefabFolder);
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ItemArt + "EmberWard.png");
        var root = new GameObject("EmberWard", typeof(CircleCollider2D), typeof(EmberWardPickup));
        root.GetComponent<CircleCollider2D>().radius = 0.45f;
        var art = new GameObject("Art", typeof(SpriteRenderer));
        art.transform.SetParent(root.transform, false);
        art.transform.localScale = Vector3.one * 1.3f;
        var renderer = art.GetComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = -5;
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, HazardPrefabFolder + "/EmberWard.prefab");
        Object.DestroyImmediate(root);
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        instance.transform.SetParent(parent, false);
        instance.transform.position = new Vector3(position.x, position.y, 0f);
    }

    // ------------------------------------------------------------------------------------------ helpers

    private static void MakeAttack<T>(string fileName, string attackName, float windUp, float active, int damage)
        where T : EnemyAttackPattern
    {
        Directory.CreateDirectory(AttackPrefabFolder);
        // Keep an existing pattern prefab: its numbers are tuned by hand and a rebuild must not reset them.
        string prefabPath = AttackPrefabFolder + "/" + typeof(T).Name + ".prefab";
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefab == null)
        {
            var go = new GameObject(typeof(T).Name, typeof(RectTransform), typeof(T));
            prefab = PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
            Object.DestroyImmediate(go);
        }

        string path = DataFolder + "/" + fileName + ".asset";
        var data = AssetDatabase.LoadAssetAtPath<EnemyAttackData>(path);
        if (data == null)
        {
            data = ScriptableObject.CreateInstance<EnemyAttackData>();
            AssetDatabase.CreateAsset(data, path);
        }
        var so = new SerializedObject(data);
        so.FindProperty("attackName").stringValue = attackName;
        so.FindProperty("windUpDuration").floatValue = windUp;
        so.FindProperty("activeDuration").floatValue = active;
        so.FindProperty("recoveryDuration").floatValue = 0.6f;
        so.FindProperty("damagePerHit").intValue = damage;
        so.FindProperty("patternPrefab").objectReferenceValue = prefab;
        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(data);
    }

    private static void SetLines(SerializedProperty array, params string[] lines)
    {
        array.arraySize = lines.Length;
        for (int i = 0; i < lines.Length; i++) array.GetArrayElementAtIndex(i).stringValue = lines[i];
    }

    private static void ImportSprite(string path)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) { AssetDatabase.ImportAsset(path); importer = AssetImporter.GetAtPath(path) as TextureImporter; }
        if (importer == null) return;
        if (importer.textureType == TextureImporterType.Sprite && importer.spritePixelsPerUnit == 100f &&
            importer.filterMode == FilterMode.Point) return;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 100f;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.SaveAndReimport();
    }
}
#endif
