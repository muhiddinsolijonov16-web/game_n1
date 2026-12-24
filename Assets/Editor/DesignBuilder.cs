using Game.View;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Tools > Strategiya > Dizayn: xarita ranglari va o'lchamlarini yangilaydi.</summary>
public static class DesignBuilder
{
    [MenuItem("Tools/Strategiya/Dizayn - yangi ko'rinish")]
    public static void Apply()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Dizayn", "Avval Play rejimini to'xtating.", "Tushundim");
            return;
        }

        MapView view = Object.FindAnyObjectByType<MapView>();
        MapCameraFitter fitter = Object.FindAnyObjectByType<MapCameraFitter>();
        if (view == null || fitter == null)
        {
            EditorUtility.DisplayDialog("Dizayn", "O'yin sahnasini oching.", "Tushundim");
            return;
        }

        var map = new SerializedObject(view);

        // Hudud ranglari (yorqinroq)
        SetColor(map, "neutralColor", 0.56f, 0.60f, 0.66f);
        SerializedProperty colors = map.FindProperty("playerColors");
        colors.arraySize = 4;
        colors.GetArrayElementAtIndex(0).colorValue = new Color(0.95f, 0.20f, 0.22f);
        colors.GetArrayElementAtIndex(1).colorValue = new Color(0.12f, 0.52f, 1f);
        colors.GetArrayElementAtIndex(2).colorValue = new Color(0.25f, 0.82f, 0.25f);
        colors.GetArrayElementAtIndex(3).colorValue = new Color(1f, 0.76f, 0.08f);
        SetFloat(map, "fillCenterBrightness", 1.12f);
        SetFloat(map, "fillEdgeBrightness", 0.88f);

        // Orol: sayoz suv, qoya, o't
        SetColor(map, "water1Color", 0.14f, 0.52f, 0.70f);
        SetFloat(map, "water1Expand", 1.0f);
        SetColor(map, "water2Color", 0.40f, 0.33f, 0.27f);
        SetFloat(map, "water2Expand", 0.50f);
        SetColor(map, "foamColor", 0.34f, 0.55f, 0.24f);
        SetFloat(map, "foamExpand", 0.30f);

        // Yorug'lik va soya
        SetFloat(map, "borderBrightness", 0.75f);
        SetFloat(map, "glowAlpha", 0.60f);
        SetFloat(map, "shadowOffsetY", -0.18f);
        SetFloat(map, "shadowAlpha", 0.45f);

        // Qal'a, jon nishoni, daraxtlar
        SetFloat(map, "castleSize", 1.50f);
        SetFloat(map, "castleBrightness", 0.85f);
        SetFloat(map, "badgeHeight", 0.58f);
        SetFloat(map, "dotBrightness", 0.90f);
        SetColor(map, "forestColor", 0.10f, 0.42f, 0.18f);
        SetFloat(map, "treeSize", 0.44f);
        SetFloat(map, "treesPerArea", 0.9f);
        map.ApplyModifiedProperties();

        // Tepa panel xaritani yopib qo'ymasligi uchun
        var camera = new SerializedObject(fitter);
        SetFloat(camera, "paddingTop", 2.7f);
        SetFloat(camera, "paddingBottom", 0.9f);
        camera.ApplyModifiedProperties();

        var scene = view.gameObject.scene;
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[DesignBuilder] Yangi dizayn qo'llandi.");
    }

    private static void SetFloat(SerializedObject target, string name, float value)
    {
        target.FindProperty(name).floatValue = value;
    }

    private static void SetColor(SerializedObject target, string name, float r, float g, float b)
    {
        target.FindProperty(name).colorValue = new Color(r, g, b, 1f);
    }
}