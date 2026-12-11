#if UNITY_EDITOR
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Sets up the dragon's two attacks (Tools / Battle Tower / Dragon):
///   Create attacks         makes the two pattern prefabs and two EnemyAttackData assets
///   Give attacks to Dragon puts them on the selected monster (or the object named "Dragon" in the open scene)
/// Nothing runs on its own; both are menu items.
/// </summary>
public static class DragonAttackSetup
{
    private const string PrefabFolder = "Assets/Prefabs/Attacks";
    private const string DataFolder = "Assets/Data/Enemies/Dragon";
    private const string SpriteFolder = "Assets/Art/Enemies/Dragon/";

    [MenuItem("Tools/Battle Tower/Dragon/Create attacks")]
    public static void CreateAttacks()
    {
        Directory.CreateDirectory(DataFolder);
        GameObject skyfallPrefab = MakePrefab<DragonSkyfallPattern>("DragonSkyfallPattern");
        GameObject ringPrefab = MakePrefab<DragonFlameRingPattern>("DragonFlameRingPattern");
        GameObject breathPrefab = MakePrefab<DragonBreathPattern>("DragonBreathPattern");
        MakeAttack("DragonSkyfall", "Skyfall", skyfallPrefab, FireFrames(), 1.1f, 18f, 10);
        MakeAttack("DragonFlameRing", "Ring of Flame", ringPrefab, new List<Sprite>(), 0.9f, 18f, 10);
        MakeAttack("DragonBreath", "Triple Breath", breathPrefab, new List<Sprite>(), 0.9f, 16f, 10);
        AssetDatabase.SaveAssets();
        Debug.Log("Dragon attacks created in " + DataFolder + ". Next: Tools / Battle Tower / Dragon / Give attacks to Dragon.");
    }

    [MenuItem("Tools/Battle Tower/Dragon/Give attacks to Dragon")]
    public static void GiveAttacks()
    {
        Monster monster = Selection.activeGameObject != null ? Selection.activeGameObject.GetComponent<Monster>() : null;
        if (monster == null)
        {
            GameObject dragon = GameObject.Find("Dragon");
            if (dragon != null) monster = dragon.GetComponent<Monster>();
        }
        if (monster == null)
        {
            Debug.LogWarning("Select the dragon (a GameObject with a Monster component) first, or name it \"Dragon\".");
            return;
        }
        var skyfall = AssetDatabase.LoadAssetAtPath<EnemyAttackData>(DataFolder + "/DragonSkyfall.asset");
        var ring = AssetDatabase.LoadAssetAtPath<EnemyAttackData>(DataFolder + "/DragonFlameRing.asset");
        var breath = AssetDatabase.LoadAssetAtPath<EnemyAttackData>(DataFolder + "/DragonBreath.asset");
        if (skyfall == null || ring == null || breath == null)
        {
            Debug.LogWarning("Run Tools / Battle Tower / Dragon / Create attacks first.");
            return;
        }
        var so = new SerializedObject(monster);
        SerializedProperty attacks = so.FindProperty("attacks");
        attacks.arraySize = 3;
        attacks.GetArrayElementAtIndex(0).objectReferenceValue = skyfall;
        attacks.GetArrayElementAtIndex(1).objectReferenceValue = ring;
        attacks.GetArrayElementAtIndex(2).objectReferenceValue = breath;
        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(monster);
        Debug.Log("Gave " + monster.name + " the Skyfall and Ring of Flame attacks (save the scene to keep them).", monster);
    }

    private static GameObject MakePrefab<T>(string name) where T : EnemyAttackPattern
    {
        Directory.CreateDirectory(PrefabFolder);
        string path = PrefabFolder + "/" + name + ".prefab";
        // Keep an existing pattern prefab: its numbers are tuned by hand and a rebuild must not reset them.
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null) return existing;
        var go = new GameObject(name, typeof(RectTransform), typeof(T));
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return prefab;
    }

    // The dragon's own fire animation plays on the battle screen during Skyfall.
    private static List<Sprite> FireFrames()
    {
        var frames = new List<Sprite>();
        for (int i = 0; i < 64; i++)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteFolder + "Dragon_Fire_" + i.ToString("00") + ".png");
            if (sprite == null) break;
            frames.Add(sprite);
        }
        return frames;
    }

    private static void MakeAttack(string fileName, string attackName, GameObject prefab, List<Sprite> frames,
        float windUp, float active, int damage)
    {
        string path = DataFolder + "/" + fileName + ".asset";
        var data = AssetDatabase.LoadAssetAtPath<EnemyAttackData>(path);
        if (data == null)
        {
            data = ScriptableObject.CreateInstance<EnemyAttackData>();
            AssetDatabase.CreateAsset(data, path);
        }
        var so = new SerializedObject(data);
        so.FindProperty("attackName").stringValue = attackName;
        SerializedProperty list = so.FindProperty("animationFrames");
        list.arraySize = frames.Count;
        for (int i = 0; i < frames.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = frames[i];
        so.FindProperty("framesPerSecond").floatValue = 10f;
        so.FindProperty("loopAnimation").boolValue = false;
        so.FindProperty("windUpDuration").floatValue = windUp;
        so.FindProperty("activeDuration").floatValue = active;
        so.FindProperty("recoveryDuration").floatValue = 0.6f;
        so.FindProperty("damagePerHit").intValue = damage;
        so.FindProperty("patternPrefab").objectReferenceValue = prefab;
        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(data);
    }
}
#endif
