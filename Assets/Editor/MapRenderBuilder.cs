using Game.View;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.EditorTools
{
    /// <summary>
    /// 4-bosqich uchun sahnani sozlaydi:
    /// eski MapDebug obyektini o'chiradi, eski test o'yini (Game) obyektini o'chirib qo'yadi,
    /// MapRender (MapView + MapRenderDemo) yaratadi va kameraga MapCameraFitter qo'shadi.
    /// </summary>
    public static class MapRenderBuilder
    {
        private const string RenderObjectName = "MapRender";
        private const string DebugObjectName = "MapDebug";
        private const string GameObjectName = "Game";

        [MenuItem("Tools/Xarita/Renderer: demo yaratish (4-bosqich)")]
        public static void BuildRenderDemo()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("Xarita renderi", "Avval Play rejimini to'xtating, keyin menyuni qayta tanlang.", "OK");
                return;
            }

            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || !scene.isLoaded)
            {
                EditorUtility.DisplayDialog("Xarita renderi", "Faol sahna topilmadi. Assets/Scenes/Main.unity ni oching.", "OK");
                return;
            }

            // 1) eski debug ko'rinishni olib tashlash
            GameObject mapDebug = FindRoot(scene, DebugObjectName);
            if (mapDebug != null)
            {
                Undo.DestroyObjectImmediate(mapDebug);
            }

            // 2) eski 4 hududli test o'yinini o'chirib qo'yish (yangi xarita bilan ustma-ust tushmasligi uchun)
            GameObject game = FindRoot(scene, GameObjectName);
            if (game != null && game.activeSelf)
            {
                Undo.RecordObject(game, "Game obyektini o'chirish");
                game.SetActive(false);
            }

            // 3) eski MapRender bo'lsa, qayta yaratamiz
            GameObject oldRender = FindRoot(scene, RenderObjectName);
            if (oldRender != null)
            {
                Undo.DestroyObjectImmediate(oldRender);
            }

            // 4) MapRender obyekti
            GameObject renderGo = new GameObject(RenderObjectName);
            Undo.RegisterCreatedObjectUndo(renderGo, "MapRender yaratish");
            MapView view = Undo.AddComponent<MapView>(renderGo);
            MapRenderDemo demo = Undo.AddComponent<MapRenderDemo>(renderGo);

            // 5) kamera
            Camera cam = FindCamera(scene);
            if (cam == null)
            {
                GameObject camGo = new GameObject("Main Camera");
                Undo.RegisterCreatedObjectUndo(camGo, "Kamera yaratish");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
                cam.orthographic = true;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.04f, 0.07f, 0.14f, 1f);
                camGo.transform.position = new Vector3(0f, 0f, -10f);
            }

            MapCameraFitter fitter = cam.GetComponent<MapCameraFitter>();
            if (fitter == null)
            {
                fitter = Undo.AddComponent<MapCameraFitter>(cam.gameObject);
            }

            fitter.enabled = true;

            // 6) bog'lash
            SerializedObject so = new SerializedObject(demo);
            SerializedProperty viewProp = so.FindProperty("mapView");
            SerializedProperty fitterProp = so.FindProperty("cameraFitter");
            if (viewProp != null)
            {
                viewProp.objectReferenceValue = view;
            }

            if (fitterProp != null)
            {
                fitterProp.objectReferenceValue = fitter;
            }

            so.ApplyModifiedPropertiesWithoutUndo();

            Selection.activeGameObject = renderGo;
            EditorSceneManager.MarkSceneDirty(scene);

            EditorUtility.DisplayDialog(
                "Xarita renderi",
                "Tayyor. Sahnani saqlang (Ctrl+S) va Play tugmasini bosing.",
                "OK");
        }

        [MenuItem("Tools/Xarita/Renderer: eski test xaritasiga qaytish")]
        public static void RestoreOldTestMap()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("Xarita renderi", "Avval Play rejimini to'xtating, keyin menyuni qayta tanlang.", "OK");
                return;
            }

            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || !scene.isLoaded)
            {
                return;
            }

            GameObject render = FindRoot(scene, RenderObjectName);
            if (render != null)
            {
                Undo.RecordObject(render, "MapRender o'chirish");
                render.SetActive(false);
            }

            GameObject game = FindRoot(scene, GameObjectName);
            if (game != null)
            {
                Undo.RecordObject(game, "Game yoqish");
                game.SetActive(true);
            }

            Camera cam = FindCamera(scene);
            if (cam != null)
            {
                MapCameraFitter fitter = cam.GetComponent<MapCameraFitter>();
                if (fitter != null)
                {
                    Undo.RecordObject(fitter, "MapCameraFitter o'chirish");
                    fitter.enabled = false;
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
        }

        // ------------------------------------------------------------ helpers

        private static GameObject FindRoot(Scene scene, string objectName)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i] != null && roots[i].name == objectName)
                {
                    return roots[i];
                }
            }

            return null;
        }

        private static Camera FindCamera(Scene scene)
        {
            GameObject camGo = FindRoot(scene, "Main Camera");
            if (camGo != null)
            {
                Camera c = camGo.GetComponent<Camera>();
                if (c != null)
                {
                    return c;
                }
            }

            if (Camera.main != null)
            {
                return Camera.main;
            }

            return Object.FindFirstObjectByType<Camera>();
        }
    }
}
