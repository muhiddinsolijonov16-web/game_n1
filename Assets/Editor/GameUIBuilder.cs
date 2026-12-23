using Game.View;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Tools > Strategiya > 7-bosqich: ochiq sahnaga UI qo'shadi.</summary>
public static class GameUIBuilder
{
    [MenuItem("Tools/Strategiya/7-bosqich - UI qo'shish")]
    public static void AddUI()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("UI", "Avval Play rejimini to'xtating.", "Tushundim");
            return;
        }

        GameSession session = Object.FindAnyObjectByType<GameSession>();
        if (session == null)
        {
            EditorUtility.DisplayDialog("UI", "Bu sahnada GameSession yo'q. O'yin sahnasini oching.", "Tushundim");
            return;
        }

        if (session.GetComponent<GameUI>() == null)
        {
            Undo.AddComponent<GameUI>(session.gameObject);
        }

        var scene = session.gameObject.scene;
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene) || string.IsNullOrEmpty(scene.path))
        {
            Debug.LogWarning("[GameUIBuilder] Sahna saqlanmadi.");
            return;
        }

        // telefonda aynan shu sahna ochilsin
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scene.path, true) };
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        Debug.Log("[GameUIBuilder] UI qo'shildi, sahna: " + scene.path);
    }
}