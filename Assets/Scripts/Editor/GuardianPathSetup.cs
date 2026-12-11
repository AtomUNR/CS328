using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class GuardianPathSetup
{
    private const string ScenePath = "Assets/Scenes/First Level.unity";
    private const string GroupName = "Guardian Path Traps";

    [MenuItem("Tools/Battle Tower/Install Guardian Path Traps")]
    public static void Install()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        GameObject exterior = GameObject.Find("TowerExteriorMap");
        if (exterior == null)
            throw new InvalidOperationException("First Level is missing TowerExteriorMap.");

        Transform oldGroup = exterior.transform.Find(GroupName);
        if (oldGroup != null)
            UnityEngine.Object.DestroyImmediate(oldGroup.gameObject);

        Transform group = Create(GroupName, exterior.transform, Vector3.zero).transform;
        for (int index = 0; index < 3; index++)
        {
            GameObject lane = Create($"Cannon Crossing {index + 1}", group, new Vector3(0.2f, -10f + index * 4f, 0f));
            lane.AddComponent<PathCannon>().Configure(index * 0.85f);
        }

        CreatePad("Speed Boost Pad", group, new Vector3(0.2f, -8f, 0f), 1.45f);
        CreatePad("Slow Pad", group, new Vector3(0.2f, -4f, 0f), 0.62f);
        if (!EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("Failed to save the First Level scene.");
        Debug.Log("Installed three cannon crossings and two speed pads in First Level.");
    }

    private static GameObject Create(string label, Transform parent, Vector3 position)
    {
        var obj = new GameObject(label);
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = position;
        return obj;
    }

    private static void CreatePad(string label, Transform parent, Vector3 position, float multiplier)
    {
        GameObject obj = Create(label, parent, position);
        BoxCollider2D collider = obj.AddComponent<BoxCollider2D>();
        collider.size = new Vector2(2f, 1.25f);
        collider.isTrigger = true;
        obj.AddComponent<PathSpeedPad>().Configure(multiplier);
    }
}
