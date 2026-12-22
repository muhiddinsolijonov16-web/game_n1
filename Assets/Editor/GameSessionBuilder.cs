using Game.View;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.EditorTools
{
    /// <summary>
    /// 5-bosqich uchun sahnani sozlaydi: MapRender obyektiga GameSession qo'shadi (MapView sozlamalaringiz saqlanadi),
    /// eski MapRenderDemo ni o'chirib qo'yadi, eski test o'yini (Game) obyektini nofaol qiladi,
    /// kameraga MapCameraFitter qo'shilganini tekshiradi.
    /// </summary>
    public static class GameSessionBuilder
    {
        private const string RenderObjectName = "MapRender";
        private const string DebugObjectName = "MapDebug";
        private const string GameObjectName = "Game";

        [MenuItem("Tools/Xarita/5-bosqich: o'yin sessiyasini yaratish")]
        public static void BuildSession()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("O'yin sessiyasi", "Avval Play rejimini to'xtating, keyin menyuni qayta tanlang.", "OK");
                return;
            }

            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || !scene.isLoaded)
            {
                EditorUtility.DisplayDialog("O'yin sessiyasi", "Faol sahna topilmadi. Assets/Scenes/Main.unity ni oching.", "OK");
                return;
            }

            // eski debug va eski test o'yinini olib tashlash / o'chirish
            GameObject mapDebug = FindRoot(scene, DebugObjectName);
            if (mapDebug != null)
            {
                Undo.DestroyObjectImmediate(mapDebug);
            }

            GameObject game = FindRoot(scene, GameObjectName);
            if (game != null && game.activeSelf)
            {
                Undo.RecordObject(game, "Game obyektini o'chirish");
                game.SetActive(false);
            }

            // MapRender obyekti: bor bo'lsa shuni ishlatamiz (MapView sozlamalari saqlanadi)
            GameObject renderGo = FindRoot(scene, RenderObjectName);
            if (renderGo == null)
            {
                renderGo = new GameObject(RenderObjectName);
                Undo.RegisterCreatedObjectUndo(renderGo, "MapRender yaratish");
            }

            MapView view = renderGo.GetComponent<MapView>();
            if (view == null)
            {
                view = Undo.AddComponent<MapView>(renderGo);
            }

            MapRenderDemo demo = renderGo.GetComponent<MapRenderDemo>();
            if (demo != null)
            {
                Undo.RecordObject(demo, "MapRenderDemo o'chirish");
                demo.enabled = false;
            }

            // kamera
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

            Undo.RecordObject(fitter, "MapCameraFitter yoqish");
            fitter.enabled = true;

            // GameSession
            GameSession session = renderGo.GetComponent<GameSession>();
            if (session == null)
            {
                session = Undo.AddComponent<GameSession>(renderGo);
            }

            SerializedObject so = new SerializedObject(session);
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
                "O'yin sessiyasi",
                "Tayyor. Sahnani saqlang (Ctrl+S) va Play tugmasini bosing.",
                "OK");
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