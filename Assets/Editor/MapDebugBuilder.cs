using Game.View;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > Xarita menyusi: 3-bosqich xaritasini bir bosishda sinab ko'rish uchun.
    /// </summary>
    public static class MapDebugBuilder
    {
        [MenuItem("Tools/Xarita/Debug xaritani yaratish")]
        public static void CreateDebugMap()
        {
            MapDebugView view = Object.FindFirstObjectByType<MapDebugView>();

            if (view == null)
            {
                var go = new GameObject("MapDebug");
                Undo.RegisterCreatedObjectUndo(go, "Xarita debug yaratish");
                view = go.AddComponent<MapDebugView>();
            }

            view.Rebuild();
            view.LogToConsole();

            Selection.activeGameObject = view.gameObject;
            FrameInSceneView();
            EditorSceneManager.MarkSceneDirty(view.gameObject.scene);
        }

        [MenuItem("Tools/Xarita/Yangi tasodifiy seed")]
        public static void RandomizeSeed()
        {
            MapDebugView view = Object.FindFirstObjectByType<MapDebugView>();
            if (view == null)
            {
                CreateDebugMap();
                return;
            }

            Undo.RecordObject(view, "Yangi seed");
            view.RandomizeSeed();
            EditorUtility.SetDirty(view);
            SceneView.RepaintAll();
        }

        private static void FrameInSceneView()
        {
            SceneView sceneView = SceneView.lastActiveSceneView;
            if (sceneView != null)
            {
                sceneView.in2DMode = true;
                sceneView.FrameSelected();
            }
        }
    }
}