#if UNITY_EDITOR
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Places the characters and hazards into the rooms built by TowerClimbBuilder.
/// Positions are in tiles, relative to the centre of each room (see the table in Populate).
/// Characters are never moved under a Room object, so rebuilding the rooms never destroys them.
/// </summary>
public static class TowerClimbPopulator
{
    private const string SpikePrefabPath = "Assets/Prefabs/Hazards/SpikeTrap.prefab";
    private const string DragonPng = "Assets/Art/Enemies/Dragon/Dragon.png";

    private static Dictionary<string, TowerClimbBuilder.RoomSpec> rooms;
    private static Player player;
    private static TMP_FontAsset numbersFont;

    public static void Populate(Dictionary<string, TowerClimbBuilder.RoomSpec> builtRooms)
    {
        rooms = builtRooms;
        player = Object.FindAnyObjectByType<Player>();
        numbersFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/PressStart2P Numbers SDF.asset");

        ResizePlayer();

        // ---- Characters (existing scene objects, moved into their rooms) ----
        Place("TowerGuardian", "courtyard", 0f, 4.6f);
        ShapeGuardianBlock();                                  // wide enough to fill the tower doorway
        Place("ShieldSentinel", "sentinel", 6f, -0.5f);
        Place("Flamethrower", "fire", 17f, -0.5f);
        Place("Bomb Summoner", "bomb", 3f, -0.5f);
        Place("BOSS", "wizard", 5f, -1f);                      // the wizard, now a floor guardian
        Monster dragon = MakeDragon();
        Place("Dragon", "dragon", 4f, 0f);

        // ---- Hazards ----
        BuildSpikeCorridor();
        BuildFireGallery();
        BuildCrackedWalkway();

        // The boss theme plays for the dragon.
        GameMusic music = Object.FindAnyObjectByType<GameMusic>();
        if (music != null && dragon != null)
        {
            var so = new SerializedObject(music);
            so.FindProperty("boss").objectReferenceValue = dragon;
            so.ApplyModifiedProperties();
        }
    }

    // ------------------------------------------------------------------------------------------ helpers

    private static Vector3 At(string room, float x, float y)
    {
        var r = rooms[room];
        return new Vector3(r.center.x + x, r.center.y + y, 0f);
    }

    private static void Place(string objectName, string room, float x, float y)
    {
        GameObject go = GameObject.Find(objectName);
        if (go == null) { Debug.LogWarning("Tower Climb: could not find " + objectName); return; }
        go.SetActive(true);
        go.transform.position = At(room, x, y);
        EditorUtility.SetDirty(go);
    }

    // Local bounds of the visible (non-transparent) part of a sprite, in the sprite's own units at scale 1.
    private static Bounds VisibleBounds(Sprite sprite)
    {
        Texture2D tex = sprite.texture;
        RenderTexture rt = RenderTexture.GetTemporary(tex.width, tex.height, 0, RenderTextureFormat.ARGB32);
        Graphics.Blit(tex, rt);
        RenderTexture previous = RenderTexture.active;
        RenderTexture.active = rt;
        var read = new Texture2D(tex.width, tex.height, TextureFormat.RGBA32, false);
        read.ReadPixels(new Rect(0, 0, tex.width, tex.height), 0, 0);
        read.Apply();
        RenderTexture.active = previous;
        RenderTexture.ReleaseTemporary(rt);

        Rect rect = sprite.textureRect;
        int minX = int.MaxValue, minY = int.MaxValue, maxX = -1, maxY = -1;
        for (int y = (int)rect.y; y < rect.y + rect.height; y++)
            for (int x = (int)rect.x; x < rect.x + rect.width; x++)
                if (read.GetPixel(x, y).a > 0.15f)
                {
                    if (x < minX) minX = x;
                    if (x > maxX) maxX = x;
                    if (y < minY) minY = y;
                    if (y > maxY) maxY = y;
                }
        Object.DestroyImmediate(read);

        float ppu = sprite.pixelsPerUnit;
        Vector2 pivot = sprite.pivot;   // in pixels from the rect's bottom-left
        float left = (minX - rect.x - pivot.x) / ppu, right = (maxX + 1 - rect.x - pivot.x) / ppu;
        float bottom = (minY - rect.y - pivot.y) / ppu, top = (maxY + 1 - rect.y - pivot.y) / ppu;
        return new Bounds(new Vector3((left + right) * 0.5f, (bottom + top) * 0.5f, 0f), new Vector3(right - left, top - bottom, 0f));
    }

    // ------------------------------------------------------------------------------------------ player

    // Player: about 2 tiles tall, with a small feet-sized collider so doorways 2 tiles wide are easy to use.
    private static void ResizePlayer()
    {
        if (player == null) return;
        var movement = player.GetComponent<CharacterMovement>();
        var move = new SerializedObject(movement);
        var idle = move.FindProperty("idleDown").objectReferenceValue as Sprite;
        var renderer = player.GetComponent<SpriteRenderer>();
        if (idle != null) renderer.sprite = idle;
        move.FindProperty("moveSpeed").floatValue = 8f;     // the world is bigger now
        move.ApplyModifiedProperties();

        Bounds vis = VisibleBounds(renderer.sprite);
        float s = 2f / Mathf.Max(0.01f, vis.size.y);
        player.transform.localScale = new Vector3(s, s, 1f);

        float bottom = vis.min.y;
        const float feetSize = 0.9f;                          // world units
        Vector2 offset = new Vector2(vis.center.x, bottom + feetSize * 0.5f / s);
        foreach (Collider2D collider in player.GetComponents<Collider2D>())
        {
            if (collider is CapsuleCollider2D capsule)
            {
                capsule.size = new Vector2(feetSize / s, feetSize / s);
                capsule.offset = offset;
            }
            else if (collider is BoxCollider2D box)
            {
                box.size = new Vector2(feetSize / s, feetSize / s);
                box.offset = offset;
            }
        }

        Transform feet = player.transform.Find("FeetPoint");
        if (feet != null) feet.localPosition = new Vector3(vis.center.x, bottom + 0.3f / s, 0f);
        EditorUtility.SetDirty(player);
    }

    // ------------------------------------------------------------------------------------------ characters

    // The guardian's solid body covers the whole 2-tile doorway approach so the player cannot slip past him.
    private static void ShapeGuardianBlock()
    {
        GameObject guardian = GameObject.Find("TowerGuardian");
        if (guardian == null) return;
        float s = Mathf.Abs(guardian.transform.lossyScale.x);
        foreach (BoxCollider2D box in guardian.GetComponents<BoxCollider2D>())
        {
            if (box.isTrigger) continue;
            box.size = new Vector2(1.9f / s, 3.4f / s);
            box.offset = Vector2.zero;
        }
    }

    private static Monster MakeDragon()
    {
        GameObject old = GameObject.Find("Dragon");
        if (old != null) Object.DestroyImmediate(old);

        // Dragon art: a generated placeholder. Drop real art over Dragon.png and it just works.
        var importer = (TextureImporter)AssetImporter.GetAtPath(DragonPng);
        if (importer != null && importer.spritePixelsPerUnit != 10f)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spritePixelsPerUnit = 10f;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(DragonPng);

        GameObject source = GameObject.Find("BOSS");
        if (source == null || sprite == null) { Debug.LogWarning("Tower Climb: cannot create the dragon."); return null; }
        GameObject dragon = Object.Instantiate(source);
        dragon.name = "Dragon";
        if (PrefabUtility.IsPartOfPrefabInstance(dragon))
            PrefabUtility.UnpackPrefabInstance(PrefabUtility.GetOutermostPrefabInstanceRoot(dragon), PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        dragon.SetActive(true);
        dragon.transform.localScale = new Vector3(1.1f, 1.1f, 1f);

        dragon.GetComponent<SpriteRenderer>().sprite = sprite;
        foreach (PolygonCollider2D poly in dragon.GetComponents<PolygonCollider2D>()) Object.DestroyImmediate(poly);
        foreach (BossBarrier barrier in dragon.GetComponents<BossBarrier>()) Object.DestroyImmediate(barrier);

        var body = dragon.AddComponent<BoxCollider2D>();          // solid body so the player cannot walk through him
        body.isTrigger = false;
        body.size = new Vector2(5.5f, 3f) / dragon.transform.localScale.x;
        body.offset = new Vector2(0f, -1.3f) / dragon.transform.localScale.x;
        foreach (CircleCollider2D circle in dragon.GetComponents<CircleCollider2D>())
            circle.radius = 6f / dragon.transform.localScale.x;   // press Z within this range to fight

        foreach (CharacterStats stats in dragon.GetComponents<CharacterStats>())
        {
            var so = new SerializedObject(stats);
            so.FindProperty("maxHP").intValue = 150;
            so.ApplyModifiedProperties();
        }

        Monster monster = dragon.GetComponent<Monster>();
        var m = new SerializedObject(monster);
        m.FindProperty("monsterName").stringValue = "Dragon";
        m.FindProperty("battleSprite").objectReferenceValue = sprite;
        m.FindProperty("xpReward").intValue = 100;
        m.FindProperty("moneyReward").intValue = 50;
        SetStrings(m.FindProperty("normalDialogue"), "* The dragon's breath warms the air.", "* Embers drift from its jaws.", "* The dragon watches you climb.");
        SetStrings(m.FindProperty("lowHealthDialogue"), "* The dragon's flames sputter.", "* It is wounded, but it will not yield.");
        SetStrings(m.FindProperty("defeatedDialogue"), "* The dragon's fire dies down.", "* The tower falls quiet.");
        // Placeholder attack: the existing Hellfire attack, until the dragon's own fire attacks are made.
        var attacks = m.FindProperty("attacks");
        var hellfire = AssetDatabase.LoadAssetAtPath<EnemyAttackData>("Assets/Data/Enemies/Attacks/HELLFIREATK.asset");
        attacks.arraySize = hellfire != null ? 1 : 0;
        if (hellfire != null) attacks.GetArrayElementAtIndex(0).objectReferenceValue = hellfire;
        m.ApplyModifiedProperties();

        var interaction = dragon.GetComponent<BattleInteraction>();
        var bi = new SerializedObject(interaction);
        bi.FindProperty("monster").objectReferenceValue = monster;
        bi.ApplyModifiedProperties();

        if (dragon.GetComponent<LevelBoss>() == null) dragon.AddComponent<LevelBoss>();
        EditorUtility.SetDirty(dragon);
        return monster;
    }

    private static void SetStrings(SerializedProperty array, params string[] lines)
    {
        array.arraySize = lines.Length;
        for (int i = 0; i < lines.Length; i++) array.GetArrayElementAtIndex(i).stringValue = lines[i];
    }

    // ------------------------------------------------------------------------------------------ hazards

    private static GameObject EnsureSpikePrefab()
    {
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(SpikePrefabPath);
        if (existing != null) return existing;
        var temp = new GameObject("SpikeTrap", typeof(BoxCollider2D));
        temp.GetComponent<BoxCollider2D>().size = new Vector2(4f, 4f);
        var trap = temp.AddComponent<TowerSpikeTrap>();
        trap.popupFont = numbersFont;
        var prefab = PrefabUtility.SaveAsPrefabAsset(temp, SpikePrefabPath);
        Object.DestroyImmediate(temp);
        return prefab;
    }

    private static Transform Content(string room)
    {
        return rooms[room].root.Find("Content");
    }

    private static CharacterStats PlayerStats() { return player.GetComponent<CharacterStats>(); }

    private static Collider2D PlayerBody()
    {
        foreach (Collider2D c in player.GetComponents<Collider2D>())
            if (c is CapsuleCollider2D && !c.isTrigger) return c;
        return player.GetComponent<Collider2D>();
    }

    // Spike strips across the whole corridor, each on a different phase so every one has a safe window.
    private static void BuildSpikeCorridor()
    {
        GameObject prefab = EnsureSpikePrefab();
        float[] xs = { -18f, -6f, 6f, 18f };
        for (int i = 0; i < xs.Length; i++)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, Content("spikes"));
            go.name = "SpikeTrap_" + (i + 1);
            go.transform.position = At("spikes", xs[i], -0.5f);
            go.GetComponent<BoxCollider2D>().size = new Vector2(4f, 9f);
            var trap = go.GetComponent<TowerSpikeTrap>();
            trap.playerStats = PlayerStats();
            trap.playerCollider = PlayerBody();
            trap.playerMovement = player.GetComponent<CharacterMovement>();
            trap.popupFont = numbersFont;
            trap.startDelay = i * 0.9f;
        }
    }

    private static void BuildFireGallery()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Hazards/FireTrap.prefab");
        if (prefab == null) return;
        Vector2[] spots = { new Vector2(-16f, -3f), new Vector2(-9f, 2.5f), new Vector2(-2f, -3f), new Vector2(5f, 2.5f) };
        for (int i = 0; i < spots.Length; i++)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, Content("fire"));
            go.name = "FireTrap_" + (i + 1);
            go.transform.position = At("fire", spots[i].x, spots[i].y);
            go.GetComponent<BoxCollider2D>().size = new Vector2(3.4f, 3f);
            var trap = go.GetComponent<FireTrap>();
            trap.playerStats = PlayerStats();
            trap.playerCollider = PlayerBody();
            trap.playerMovement = player.GetComponent<CharacterMovement>();
            trap.startDelay = i * 0.7f;
        }
    }

    // Collapsing pads cover most of the room; the top lane is solid, so there is always a way across.
    private static void BuildCrackedWalkway()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Hazards/CollapsingFloor.prefab");
        if (prefab == null) return;
        Transform respawn = rooms["cracked"].root.Find("Spawns/From_stairs2");
        Transform feet = player.transform.Find("FeetPoint");
        float[] ys = { -4.6f, -1.8f, 1.0f };
        for (int i = 0; i < ys.Length; i++)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, Content("cracked"));
            go.name = "CollapsingFloor_" + (i + 1);
            go.transform.position = At("cracked", 0f, ys[i]);
            go.transform.localScale = new Vector3(go.transform.localScale.x * 2.4f, go.transform.localScale.y, go.transform.localScale.z);
            var trap = go.GetComponent<CollapsingFloorTrap>();
            trap.playerStats = PlayerStats();
            trap.playerCollider = PlayerBody();
            trap.playerMovement = player.GetComponent<CharacterMovement>();
            trap.roomEntranceRespawn = respawn;
            trap.feetPoint = feet;
        }
    }
}
#endif
