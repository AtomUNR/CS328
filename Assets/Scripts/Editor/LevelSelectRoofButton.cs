using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Adds a "Floor 3" button to the Level Select scene that loads the Tower Roof. It copies the Floor 2 button
/// (same look), puts it under it and moves Quit down one slot. Safe to run twice.
/// </summary>
public static class LevelSelectRoofButton
{
    private const string ScenePath = "Assets/Scenes/Level Select.unity";

    [MenuItem("Tools/Battle Tower/Add Tower Roof to Level Select")]
    public static void Run()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        var manager = Object.FindAnyObjectByType<LevelSelectManager>();
        Button floor2 = FindButton("Floor 2 Button");
        Button quit = FindButton("Quit Button");
        if (manager == null || floor2 == null || quit == null)
        {
            Debug.LogError("Level Select: could not find the manager, Floor 2 button or Quit button.");
            return;
        }
        if (FindButton("Floor 3 Button") != null)
        {
            Debug.Log("Level Select already has a Floor 3 button.");
            return;
        }

        var copy = Object.Instantiate(floor2.gameObject, floor2.transform.parent);
        copy.name = "Floor 3 Button";
        var rect = copy.GetComponent<RectTransform>();
        var floor2Rect = floor2.GetComponent<RectTransform>();
        var quitRect = quit.GetComponent<RectTransform>();

        // Floor 2 and Quit were 139 apart; keep that spacing: Floor 3 takes Quit's slot, Quit moves down one.
        float step = floor2Rect.anchoredPosition.y - quitRect.anchoredPosition.y;
        rect.anchoredPosition = quitRect.anchoredPosition;
        quitRect.anchoredPosition = new Vector2(quitRect.anchoredPosition.x, quitRect.anchoredPosition.y - step);

        TMP_Text label = copy.GetComponentInChildren<TMP_Text>();
        if (label != null) label.text = "Floor 3";

        // Re-wire the clone: remove the copied Floor 2 click, point it at the new method.
        Button button = copy.GetComponent<Button>();
        for (int i = button.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
            UnityEventTools.RemovePersistentListener(button.onClick, i);
        UnityEventTools.AddPersistentListener(button.onClick, manager.LoadFloor3);

        EditorUtility.SetDirty(copy);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Added a Floor 3 (Tower Roof) button to Level Select.");
    }

    private static Button FindButton(string name)
    {
        foreach (Button b in Object.FindObjectsByType<Button>(FindObjectsInactive.Include))
            if (b.name == name) return b;
        return null;
    }
}
