using UnityEngine;
using Game.Core;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Game.View
{
    /// <summary>
    /// 3-bosqich uchun vaqtinchalik ko'rinish: Core'da yaratilgan xaritani chiziqlar bilan chizadi
    /// va hududlar hamda qo'shnilarini Console'ga chiqaradi. 4-bosqichda haqiqiy chizish bilan almashtiriladi.
    /// - Scene oynasida: Gizmos bilan (Play shart emas).
    /// - Game oynasida: Play bosilganda SpriteRenderer bilan (Gizmos tugmasi shart emas).
    /// </summary>
    public sealed class MapDebugView : MonoBehaviour
    {
        [Header("Asosiy")]
        [SerializeField] private int seed = 12345;
        [SerializeField] private int playerCount = 2;
        [Tooltip("0 bo'lsa hudud soni Min/Max orasida tasodifiy tanlanadi")]
        [SerializeField] private int forcedTerritoryCount = 0;

        [Header("Xarita o'lchami")]
        [SerializeField] private float width = 9f;
        [SerializeField] private float height = 16f;
        [SerializeField] private float edgeMargin = 0.8f;

        [Header("Hudud soni")]
        [SerializeField] private int minTerritories = 8;
        [SerializeField] private int maxTerritories = 12;

        [Header("Algoritm")]
        [SerializeField] private int lloydIterations = 3;
        [SerializeField] private float minSharedEdgeLength = 0.7f;
        [SerializeField] private float minPointDistanceFactor = 0.75f;
        [SerializeField] private float minRegionAreaFactor = 0.4f;

        [Header("Ko'rinish")]
        [SerializeField] private bool showLabels = true;
        [SerializeField] private float siteRadius = 0.12f;
        [SerializeField] private float lineWidth = 0.06f;
        [SerializeField] private int labelFontSize = 36;
        [SerializeField] private int sortingOrderBase = 50;

        private MapData _map;
        private bool _buildFailed;
        private bool _linesDirty;
        private GameObject _linesRoot;
        private Texture2D _pixelTexture;
        private Sprite _pixelSprite;

        /// <summary>Joriy xarita (kerak bo'lsa yaratiladi). Xato bo'lsa null.</summary>
        public MapData CurrentMap
        {
            get
            {
                if (_map == null && !_buildFailed)
                {
                    Rebuild();
                }

                return _map;
            }
        }

        private void Start()
        {
            LogToConsole();
            if (Application.isPlaying)
            {
                BuildLines();
            }
        }

        private void Update()
        {
            // Play paytida Inspector'da qiymat o'zgarsa, chiziqlar qayta quriladi.
            if (_linesDirty && Application.isPlaying)
            {
                _linesDirty = false;
                Rebuild();
                BuildLines();
            }
        }

        private void OnValidate()
        {
            _map = null;
            _buildFailed = false;
            _linesDirty = true;
        }

        private void OnDestroy()
        {
            if (_pixelSprite != null)
            {
                Destroy(_pixelSprite);
            }

            if (_pixelTexture != null)
            {
                Destroy(_pixelTexture);
            }
        }

        /// <summary>Hozirgi sozlamalar bilan xaritani qayta yaratadi.</summary>
        public void Rebuild()
        {
            _buildFailed = false;

            var cfg = new MapGenConfig
            {
                Width = width,
                Height = height,
                EdgeMargin = edgeMargin,
                MinTerritories = minTerritories,
                MaxTerritories = maxTerritories,
                ForcedTerritoryCount = forcedTerritoryCount,
                PlayerCount = playerCount,
                LloydIterations = lloydIterations,
                MinSharedEdgeLength = minSharedEdgeLength,
                MinPointDistanceFactor = minPointDistanceFactor,
                MinRegionAreaFactor = minRegionAreaFactor
            };

            try
            {
                _map = MapGenerator.Generate(seed, cfg);
            }
            catch (System.Exception e)
            {
                _map = null;
                _buildFailed = true;
                Debug.LogError("Xaritani yaratib bo'lmadi: " + e.Message);
            }
        }

        /// <summary>Hududlar va ularning qo'shnilarini Console'ga chiqaradi.</summary>
        public void LogToConsole()
        {
            MapData map = CurrentMap;
            if (map == null)
            {
                return;
            }

            Debug.Log(map.ToDebugString());
        }

        /// <summary>Yangi tasodifiy seed tanlab, xaritani qayta yaratadi va Console'ga chiqaradi.</summary>
        public void RandomizeSeed()
        {
            seed = Random.Range(0, 1000000);
            Rebuild();
            LogToConsole();
            if (Application.isPlaying)
            {
                BuildLines();
            }
        }

        [ContextMenu("Konsolga chiqar")]
        private void ContextLog()
        {
            LogToConsole();
        }

        [ContextMenu("Yangi tasodifiy seed")]
        private void ContextRandomize()
        {
            RandomizeSeed();
        }

        // ------------------------------------------------------------------
        // Game oynasi (Play): SpriteRenderer bilan chizish
        // ------------------------------------------------------------------

        private Vector3 Origin(MapData map)
        {
            return transform.position - new Vector3((float)map.Width * 0.5f, (float)map.Height * 0.5f, 0f);
        }

        private Sprite GetPixelSprite()
        {
            if (_pixelSprite == null)
            {
                _pixelTexture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                _pixelTexture.SetPixel(0, 0, Color.white);
                _pixelTexture.Apply();
                _pixelTexture.filterMode = FilterMode.Point;

                // 1 piksel = 1 birlik: scale to'g'ridan-to'g'ri o'lcham bo'ladi.
                _pixelSprite = Sprite.Create(_pixelTexture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
            }

            return _pixelSprite;
        }

        private void BuildLines()
        {
            if (_linesRoot != null)
            {
                Destroy(_linesRoot);
                _linesRoot = null;
            }

            MapData map = CurrentMap;
            if (map == null)
            {
                return;
            }

            _linesRoot = new GameObject("MapDebugLines");
            _linesRoot.transform.SetParent(transform, false);

            Vector3 origin = Origin(map);
            Color cyan = new Color(0.2f, 0.9f, 1f, 1f);
            Color white = new Color(1f, 1f, 1f, 0.8f);
            Color frameColor = new Color(1f, 1f, 1f, 0.35f);

            // Xarita ramkasi
            Vector3 c0 = origin;
            Vector3 c1 = origin + new Vector3((float)map.Width, 0f, 0f);
            Vector3 c2 = origin + new Vector3((float)map.Width, (float)map.Height, 0f);
            Vector3 c3 = origin + new Vector3(0f, (float)map.Height, 0f);
            CreateSegment("Ramka", c0, c1, frameColor, lineWidth, sortingOrderBase);
            CreateSegment("Ramka", c1, c2, frameColor, lineWidth, sortingOrderBase);
            CreateSegment("Ramka", c2, c3, frameColor, lineWidth, sortingOrderBase);
            CreateSegment("Ramka", c3, c0, frameColor, lineWidth, sortingOrderBase);

            // Hudud chegaralari
            for (int i = 0; i < map.RegionCount; i++)
            {
                MapPoint[] poly = map.Regions[i].Polygon;
                for (int k = 0; k < poly.Length; k++)
                {
                    CreateSegment("Hudud " + i, ToWorld(poly[k], origin), ToWorld(poly[(k + 1) % poly.Length], origin), cyan, lineWidth, sortingOrderBase + 1);
                }
            }

            // Qo'shnilik chiziqlari
            for (int i = 0; i < map.Edges.Count; i++)
            {
                MapEdge e = map.Edges[i];
                CreateSegment("Qoshni " + e.A + "-" + e.B, ToWorld(map.Regions[e.A].Site, origin), ToWorld(map.Regions[e.B].Site, origin), white, lineWidth * 0.6f, sortingOrderBase + 2);
            }

            // Boshlang'ich hududlar (qizil katta kvadrat)
            for (int i = 0; i < map.StartRegionIds.Count; i++)
            {
                int id = map.StartRegionIds[i];
                if (map.IsValidRegion(id))
                {
                    CreateSquare("Boshlangich " + i, ToWorld(map.Regions[id].Site, origin), siteRadius * 4f, Color.red, sortingOrderBase + 3);
                }
            }

            // Qal'a nuqtalari (sariq kvadrat)
            for (int i = 0; i < map.RegionCount; i++)
            {
                CreateSquare("Qala " + i, ToWorld(map.Regions[i].Site, origin), siteRadius * 2f, Color.yellow, sortingOrderBase + 4);
            }
        }

        private void CreateSegment(string objectName, Vector3 a, Vector3 b, Color color, float thickness, int order)
        {
            Vector3 d = b - a;
            float length = d.magnitude;
            if (length < 1e-5f)
            {
                return;
            }

            var go = new GameObject(objectName);
            go.transform.SetParent(_linesRoot.transform, false);
            go.transform.position = (a + b) * 0.5f;
            go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            // Uzunlikni qalinlikcha uzaytiramiz: burchaklarda tirqish qolmasin.
            go.transform.localScale = new Vector3(length + thickness, thickness, 1f);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = GetPixelSprite();
            sr.color = color;
            sr.sortingOrder = order;
        }

        private void CreateSquare(string objectName, Vector3 center, float size, Color color, int order)
        {
            var go = new GameObject(objectName);
            go.transform.SetParent(_linesRoot.transform, false);
            go.transform.position = center;
            go.transform.localScale = new Vector3(size, size, 1f);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = GetPixelSprite();
            sr.color = color;
            sr.sortingOrder = order;
        }

        /// <summary>Play paytida hudud raqamlarini Game oynasida yozadi.</summary>
        private void OnGUI()
        {
            if (!showLabels || !Application.isPlaying)
            {
                return;
            }

            MapData map = _map;
            Camera cam = Camera.main;
            if (map == null || cam == null)
            {
                return;
            }

            var style = new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.Max(8, labelFontSize),
                fontStyle = FontStyle.Bold
            };
            style.normal.textColor = Color.white;

            Vector3 origin = Origin(map);
            for (int i = 0; i < map.RegionCount; i++)
            {
                Vector3 world = ToWorld(map.Regions[i].Site, origin) + new Vector3(0.15f, 0.25f, 0f);
                Vector3 screen = cam.WorldToScreenPoint(world);
                if (screen.z < 0f)
                {
                    continue;
                }

                string text = i.ToString();
                for (int p = 0; p < map.StartRegionIds.Count; p++)
                {
                    if (map.StartRegionIds[p] == i)
                    {
                        text += " (O'yinchi " + p + ")";
                    }
                }

                GUI.Label(new Rect(screen.x, Screen.height - screen.y - labelFontSize, 600f, labelFontSize * 2f), text, style);
            }
        }

        // ------------------------------------------------------------------
        // Scene oynasi: Gizmos
        // ------------------------------------------------------------------

        private void OnDrawGizmos()
        {
            MapData map = CurrentMap;
            if (map == null)
            {
                return;
            }

            Vector3 origin = Origin(map);

            // Xarita ramkasi
            Gizmos.color = new Color(1f, 1f, 1f, 0.35f);
            Vector3 c0 = origin;
            Vector3 c1 = origin + new Vector3((float)map.Width, 0f, 0f);
            Vector3 c2 = origin + new Vector3((float)map.Width, (float)map.Height, 0f);
            Vector3 c3 = origin + new Vector3(0f, (float)map.Height, 0f);
            Gizmos.DrawLine(c0, c1);
            Gizmos.DrawLine(c1, c2);
            Gizmos.DrawLine(c2, c3);
            Gizmos.DrawLine(c3, c0);

            // Hudud chegaralari
            Gizmos.color = new Color(0.2f, 0.9f, 1f, 1f);
            for (int i = 0; i < map.RegionCount; i++)
            {
                MapPoint[] poly = map.Regions[i].Polygon;
                for (int k = 0; k < poly.Length; k++)
                {
                    Gizmos.DrawLine(ToWorld(poly[k], origin), ToWorld(poly[(k + 1) % poly.Length], origin));
                }
            }

            // Qo'shnilik chiziqlari
            Gizmos.color = new Color(1f, 1f, 1f, 0.8f);
            for (int i = 0; i < map.Edges.Count; i++)
            {
                MapEdge e = map.Edges[i];
                Gizmos.DrawLine(ToWorld(map.Regions[e.A].Site, origin), ToWorld(map.Regions[e.B].Site, origin));
            }

            // Qal'a nuqtalari
            Gizmos.color = Color.yellow;
            for (int i = 0; i < map.RegionCount; i++)
            {
                Gizmos.DrawSphere(ToWorld(map.Regions[i].Site, origin), siteRadius);
            }

            // Boshlang'ich hududlar (qizil halqa)
            Gizmos.color = Color.red;
            for (int i = 0; i < map.StartRegionIds.Count; i++)
            {
                int id = map.StartRegionIds[i];
                if (map.IsValidRegion(id))
                {
                    Gizmos.DrawWireSphere(ToWorld(map.Regions[id].Site, origin), siteRadius * 2.5f);
                }
            }

#if UNITY_EDITOR
            if (showLabels && !Application.isPlaying)
            {
                for (int i = 0; i < map.RegionCount; i++)
                {
                    string text = i.ToString();
                    for (int p = 0; p < map.StartRegionIds.Count; p++)
                    {
                        if (map.StartRegionIds[p] == i)
                        {
                            text += "  (O'yinchi " + p + ")";
                        }
                    }

                    Vector3 pos = ToWorld(map.Regions[i].Site, origin) + new Vector3(0.15f, 0.25f, 0f);
                    Handles.Label(pos, text);
                }
            }
#endif
        }

        private static Vector3 ToWorld(MapPoint p, Vector3 origin)
        {
            return origin + new Vector3((float)p.X, (float)p.Y, 0f);
        }
    }
}