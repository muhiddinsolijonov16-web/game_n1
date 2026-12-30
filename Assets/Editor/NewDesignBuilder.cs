using Game.View;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Resources/UI2 rasmlari import bo'lganda sozlamalarini o'zi to'g'rilaydi.</summary>
public sealed class Ui2TextureSettings : AssetPostprocessor
{
    private void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Resources/UI2/")) return;

        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.textureCompression = TextureImporterCompression.CompressedHQ;
    }
}

/// <summary>Tools > Strategiya > Yangi interfeys: bir bosishda o'rnatadi.</summary>
public static class NewDesignBuilder
{
    [MenuItem("Tools/Strategiya/Yangi interfeys - o'rnatish")]
    public static void Install()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Interfeys", "Avval Play rejimini to'xtating.", "Tushundim");
            return;
        }

        GameSession session = Object.FindAnyObjectByType<GameSession>();
        if (session == null)
        {
            EditorUtility.DisplayDialog("Interfeys", "Assets/Scenes/Main sahnasini oching.", "Tushundim");
            return;
        }

        AssetDatabase.ImportAsset("Assets/Resources/UI2",
            ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);

        if (session.GetComponent<GameUI>() == null) Undo.AddComponent<GameUI>(session.gameObject);

        var scene = session.gameObject.scene;
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene) || string.IsNullOrEmpty(scene.path))
        {
            Debug.LogWarning("[NewDesignBuilder] Sahna saqlanmadi.");
            return;
        }

        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scene.path, true) };
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        EditorUtility.DisplayDialog("Interfeys", "Tayyor! Endi Play tugmasini bosing.", "OK");
    }

    [MenuItem("Tools/Strategiya/Sinov - telefondagi ma'lumotni tozalash")]
    public static void ClearPrefs()
    {
        if (EditorUtility.DisplayDialog("Sinov", "Statistika, level va hisob kodi o'chadi. Davom etasizmi?",
                "Ha", "Yo'q"))
        {
            PlayerPrefs.DeleteAll();
        }
    }
}
