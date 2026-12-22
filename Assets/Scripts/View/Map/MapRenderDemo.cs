using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.View
{
    /// <summary>
    /// VAQTINCHALIK demo (4-bosqich): xarita yaratadi, MapView orqali chizadi va ranglar/jonlarni sinash uchun
    /// bir nechta hududni o'yinchilarga bo'lib beradi. O'yin simulyatsiyasiga ulanganda (5-6 bosqich) olib tashlanadi.
    /// </summary>
    public sealed class MapRenderDemo : MonoBehaviour
    {
        [Header("Bog'lanishlar (bo'sh bo'lsa avtomatik topiladi)")]
        [SerializeField] private MapView mapView;
        [SerializeField] private MapCameraFitter cameraFitter;

        [Header("Xarita")]
        [SerializeField] private int seed = 12345;
        [SerializeField] private bool randomSeedOnStart = true;

        [Header("Demo holati")]
        [SerializeField] private int startHp = 3;
        [SerializeField] private int neutralHp = 2;
        [SerializeField] private bool paintExtraRegions = true;
        [Range(0f, 1f)] [SerializeField] private float extraRegionChance = 0.5f;
        [SerializeField] private int extraMaxHp = 5;

        [Header("Ekrandagi yozuv (OnGUI)")]
        [SerializeField] private bool showOverlay = true;
        [SerializeField] private float overlayFontScale = 0.022f;

        private MapData currentData;
        private GUIStyle labelStyle;
        private GUIStyle buttonStyle;
        private int styleFontSize = -1;

        // ------------------------------------------------------------ lifecycle

        private void Start()
        {
            if (mapView == null)
            {
                mapView = GetComponent<MapView>();
            }

            if (mapView == null)
            {
                mapView = FindFirstObjectByType<MapView>();
            }

            if (cameraFitter == null)
            {
                cameraFitter = FindFirstObjectByType<MapCameraFitter>();
            }

            if (mapView == null)
            {
                Debug.LogError("[MapRenderDemo] MapView topilmadi. Tools > Xarita > Renderer: demo yaratish menyusidan foydalaning.");
                enabled = false;
                return;
            }

            if (randomSeedOnStart)
            {
                seed = Random.Range(1, 1000000);
            }

            Rebuild();
        }

        // ------------------------------------------------------------ public

        public void Rebuild()
        {
            if (mapView == null)
            {
                return;
            }

            currentData = MapGenerator.Generate(seed);
            if (currentData == null)
            {
                Debug.LogError("[MapRenderDemo] MapGenerator null qaytardi.");
                return;
            }

            mapView.Build(currentData);

            if (cameraFitter != null)
            {
                cameraFitter.SetMapSize((float)currentData.Width, (float)currentData.Height);
            }

            PaintDemoOwners();
        }

        // ------------------------------------------------------------ helpers

        private void PaintDemoOwners()
        {
            if (currentData == null || !mapView.IsBuilt)
            {
                return;
            }

            System.Random rng = new System.Random(seed);
            int playerCount = currentData.StartRegionIds.Count;

            HashSet<int> startIds = new HashSet<int>();
            for (int i = 0; i < playerCount; i++)
            {
                startIds.Add(currentData.StartRegionIds[i]);
            }

            for (int i = 0; i < currentData.Regions.Count; i++)
            {
                MapRegion region = currentData.Regions[i];
                if (region == null || startIds.Contains(region.Id))
                {
                    continue;
                }

                if (paintExtraRegions && playerCount > 0 && rng.NextDouble() < extraRegionChance)
                {
                    mapView.SetOwner(region.Id, rng.Next(playerCount));
                    mapView.SetHp(region.Id, rng.Next(1, Mathf.Max(2, extraMaxHp + 1)));
                }
                else
                {
                    mapView.SetOwner(region.Id, -1);
                    mapView.SetHp(region.Id, neutralHp);
                }
            }

            for (int i = 0; i < playerCount; i++)
            {
                int regionId = currentData.StartRegionIds[i];
                mapView.SetOwner(regionId, i);
                mapView.SetHp(regionId, startHp);
            }
        }

        private void EnsureStyles(int fontSize)
        {
            if (labelStyle != null && buttonStyle != null && styleFontSize == fontSize)
            {
                return;
            }

            labelStyle = new GUIStyle(GUI.skin.label);
            labelStyle.fontSize = fontSize;
            labelStyle.normal.textColor = Color.white;

            buttonStyle = new GUIStyle(GUI.skin.button);
            buttonStyle.fontSize = fontSize;

            styleFontSize = fontSize;
        }

        private void OnGUI()
        {
            if (!showOverlay || currentData == null)
            {
                return;
            }

            int fontSize = Mathf.Max(12, Mathf.RoundToInt(Screen.height * overlayFontScale));
            EnsureStyles(fontSize);

            float h = fontSize * 2.2f;
            float pad = fontSize * 0.5f;
            float w = fontSize * 8f;

            GUI.Label(
                new Rect(pad, pad, w * 3f, h),
                "Seed: " + seed + "   |   Hududlar: " + currentData.RegionCount,
                labelStyle);

            if (GUI.Button(new Rect(pad, pad + h, w, h), "Yangi xarita", buttonStyle))
            {
                seed = Random.Range(1, 1000000);
                Rebuild();
            }

            if (GUI.Button(new Rect(pad * 2f + w, pad + h, w * 0.5f, h), "-1", buttonStyle))
            {
                seed--;
                Rebuild();
            }

            if (GUI.Button(new Rect(pad * 3f + w * 1.5f, pad + h, w * 0.5f, h), "+1", buttonStyle))
            {
                seed++;
                Rebuild();
            }
        }
    }
}
