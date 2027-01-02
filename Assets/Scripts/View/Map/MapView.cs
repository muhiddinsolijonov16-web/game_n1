using System.Collections.Generic;
using Game.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.View
{
    /// <summary>
    /// MapData'ni orol ko'rinishida chizadi: okean, qirg'oq ko'pigi, organik chegarali hududlar, neon yorug'lik,
    /// daraxtlar, qal'a, askar nuqtalari va yurak + jon nishoni.
    /// Faqat ko'rinish: o'yin qoidalarini bilmaydi. Egasi va jonni tashqaridan SetOwner / SetHp bilan beramiz.
    /// </summary>
    public sealed class MapView : MonoBehaviour
    {
        // chizish tartibi (sortingOrder, pastdan yuqoriga)
        private const int OrderOcean = -20;
        private const int OrderWater1 = -16;
        private const int OrderWater2 = -15;
        private const int OrderCliffLow = -13;
        private const int OrderCliffHigh = -12;
        private const int OrderFoam = -11;
        private const int OrderShadow = 0;
        private const int OrderFill = 1;
        private const int OrderGlowWide = 2;
        private const int OrderGlow = 3;
        private const int OrderLight = 2;
        private const int OrderBadgeGlow = 8;
        private const int OrderBorder = 4;
        private const int OrderTrees = 5;
        private const int OrderCastleShadow = 6;
        private const int OrderCastle = 7;
        private const int OrderDots = 8;
        private const int OrderBadgeRim = 9;
        private const int OrderBadgePill = 10;
        private const int OrderBadgeHeart = 11;
        private const int OrderDigit = 12;

        private const int MaxDigits = 3;
        private const int MaxDots = 16;

        // ------------------------------------------------------------ sozlamalar

        [Header("Ranglar")]
        [SerializeField] private Color neutralColor = new Color(0.40f, 0.44f, 0.50f, 1f);
        [SerializeField]
        private Color[] playerColors =
        {
            new Color(0.90f, 0.25f, 0.30f, 1f), // 0: qizil
            new Color(0.25f, 0.55f, 0.98f, 1f), // 1: ko'k
            new Color(0.25f, 0.80f, 0.45f, 1f), // 2: yashil
            new Color(0.95f, 0.78f, 0.15f, 1f)  // 3: sariq
        };
        [SerializeField] private bool heartUsesOwnerColor = true;
        [SerializeField] private Color heartColor = new Color(1f, 0.30f, 0.38f, 1f);
        [SerializeField] private Color digitColor = Color.white;
        [SerializeField] private Color badgeColor = new Color(0.04f, 0.08f, 0.17f, 0.88f);
        [SerializeField] private Color forestColor = new Color(0.12f, 0.36f, 0.17f, 1f);

        [Header("Orol shakli (organik chegara)")]
        [Tooltip("Hudud tomonlari shuncha uzunlikdagi bo'laklarga bo'linadi (kichikroq = silliqroq, lekin og'irroq).")]
        [SerializeField] private float segmentLength = 0.6f;
        [Tooltip("Chegaralar qanchalik egri-bugri (xarita birligida). 0 = to'g'ri chiziq.")]
        [SerializeField] private float warpAmplitude = 0.20f;
        [SerializeField] private float warpFrequency = 0.35f;
        [Tooltip("Xarita burchaklari qanchalik yumaloqlanadi (0..1).")]
        [Range(0f, 1f)] [SerializeField] private float cornerRound = 0.22f;
        [Tooltip("Qirg'oqda egri-bugrilik shuncha marta kuchliroq.")]
        [SerializeField] private float coastBoost = 1.2f;
        [Tooltip("Qo'shni hududlar orasidagi bo'shliqning yarmi.")]
        [SerializeField] private float regionGap = 0.03f;
        [SerializeField] private float fillCenterBrightness = 1.05f;
        [SerializeField] private float fillEdgeBrightness = 0.72f;

        [Header("Okean va qirg'oq")]
        [SerializeField] private Vector2 oceanSize = new Vector2(70f, 50f);
        [SerializeField] private Color oceanTopColor = new Color(0.10f, 0.28f, 0.55f, 1f);
        [SerializeField] private Color oceanBottomColor = new Color(0.03f, 0.12f, 0.30f, 1f);
        [SerializeField] private Color water1Color = new Color(0.09f, 0.30f, 0.52f, 1f);
        [SerializeField] private float water1Expand = 0.95f;
        [SerializeField] private Color water2Color = new Color(0.15f, 0.44f, 0.65f, 1f);
        [SerializeField] private float water2Expand = 0.50f;
        [SerializeField] private Color foamColor = new Color(0.80f, 0.93f, 0.97f, 1f);
        [SerializeField] private float foamExpand = 0.14f;

        [Header("Chegara va neon yorug'lik")]
        [SerializeField] private float borderThickness = 0.05f;
        [Range(0f, 1f)] [SerializeField] private float borderBrightness = 0.45f;
        [SerializeField] private float glowThickness = 0.32f;
        [Range(0f, 1f)] [SerializeField] private float glowAlpha = 0.40f;
        [SerializeField] private float glowWideThickness = 0.75f;
        [Range(0f, 1f)] [SerializeField] private float glowWideAlpha = 0.18f;
        [Tooltip("Egasiz (neytral) hudud yorug'ligi shuncha marta kuchsizroq.")]
        [Range(0f, 1f)] [SerializeField] private float neutralGlowFactor = 0.45f;

        [Header("Soya")]
        [SerializeField] private float shadowOffsetY = -0.12f;
        [Range(0f, 1f)] [SerializeField] private float shadowAlpha = 0.35f;
        [SerializeField] private float castleShadowOffsetY = -0.06f;
        [Range(0f, 1f)] [SerializeField] private float castleShadowAlpha = 0.35f;

        [Header("Qal'a")]
        [SerializeField] private float castleSize = 1.35f;
        [SerializeField] private Vector2 castleOffset = new Vector2(0f, 0.30f);
        [Range(0f, 1f)] [SerializeField] private float castleBrightness = 0.55f;

        [Header("Baza rasmi (Resources/Bases)")]
        [SerializeField] private float baseArtSize = 2.1f;
        [Tooltip("Orol qoyasining balandligi (2.5D ko'rinish).")]
        [SerializeField] private float cliffHeight = 0.45f;

        [Header("Jon nishoni (yurak + raqam)")]
        [SerializeField] private Vector2 badgeOffset = new Vector2(0f, 1.18f);
        [SerializeField] private float badgeHeight = 0.42f;
        [SerializeField] private float badgeRimThickness = 0.04f;
        [Tooltip("Yurak balandligi = nishon balandligi * shu koeffitsiyent.")]
        [SerializeField] private float heartHeightFactor = 0.70f;
        [Tooltip("Raqam balandligi = nishon balandligi * shu koeffitsiyent.")]
        [SerializeField] private float digitHeightFactor = 0.60f;
        [SerializeField] private float digitSpacing = 0.12f;

        [Header("Askar nuqtalari (qal'a oldida)")]
        [Tooltip("Har bir jon uchun nechta nuqta (0 = o'chiq). Eng ko'pi 16.")]
        [SerializeField] private int garrisonDotsPerHp = 2;
        [SerializeField] private float dotSize = 0.13f;
        [SerializeField] private Vector2 dotArcCenter = new Vector2(0f, -0.22f);
        [SerializeField] private Vector2 dotArcRadii = new Vector2(0.95f, 0.36f);
        [Range(0f, 1f)] [SerializeField] private float dotBrightness = 0.65f;

        [Header("Daraxtlar")]
        [Tooltip("1 birlik yuzaga nechta daraxt (0 = daraxtsiz).")]
        [SerializeField] private float treesPerArea = 0.8f;
        [SerializeField] private int maxTreesPerRegion = 28;
        [SerializeField] private float treeSize = 0.34f;
        [Tooltip("Daraxtlar hudud chegarasidan shuncha uzoqda bo'ladi.")]
        [SerializeField] private float treeEdgeMargin = 0.30f;
        [Tooltip("Qal'a atrofidagi daraxtsiz oval (yarim eni va yarim balandligi).")]
        [SerializeField] private Vector2 treeClearRadii = new Vector2(1.05f, 1.50f);
        [SerializeField] private Vector2 treeClearOffset = new Vector2(0f, 0.45f);

        [Header("Boshqa")]
        [SerializeField] private int sortingOrderBase = 0;
        [Tooltip("Bo'sh qoldirilsa avtomatik shader topiladi (Sprites/Default). Build'da muammo bo'lsa, shu yerga material bering.")]
        [SerializeField] private Material meshMaterialOverride;

        // ------------------------------------------------------------ holat

        private sealed class RegionVisual
        {
            public int Id;
            public int OwnerIndex = -1;
            public int Hp;
            public Color BaseColor;
            public Transform Root;
            public Mesh FillMesh;
            public Color[] FillColors;
            public readonly List<SpriteRenderer> GlowWides = new List<SpriteRenderer>();
            public readonly List<SpriteRenderer> Glows = new List<SpriteRenderer>();
            public readonly List<SpriteRenderer> Cores = new List<SpriteRenderer>();
            public readonly List<SpriteRenderer> Trees = new List<SpriteRenderer>();
            public readonly List<float> TreeVariance = new List<float>();
            public SpriteRenderer Castle;
            public SpriteRenderer CastleShadow;
            public SpriteRenderer BadgeRim;
            public SpriteRenderer BadgeGlow;
            public SpriteRenderer BadgePill;
            public SpriteRenderer BadgeHeart;
            public readonly SpriteRenderer[] Digits = new SpriteRenderer[MaxDigits];
            public readonly SpriteRenderer[] Dots = new SpriteRenderer[MaxDots];
            public Vector2 SitePos;
            public Vector2 CastlePos;
            public float BaseSize;
            public Vector2 BadgePos;
        }

        private readonly Dictionary<int, RegionVisual> visuals = new Dictionary<int, RegionVisual>();
        private readonly List<Mesh> meshes = new List<Mesh>();
        private MapData data;
        private MapSpriteSet sprites;
        private Material fillMaterial;
        private Material plainMaterial;
        private GameObject mapRoot;
        private Vector2 mapHalf;
        private Vector2 mapSize;

        public bool IsBuilt
        {
            get { return mapRoot != null && data != null; }
        }

        public MapData Data
        {
            get { return data; }
        }

        // ------------------------------------------------------------ lifecycle

        private void OnDestroy()
        {
            Clear();
        }

        // ------------------------------------------------------------ public

        /// <summary>Xaritani noldan quradi. Eski ko'rinish tozalanadi.</summary>
        public void Build(MapData mapData)
        {
            Clear();

            if (mapData == null)
            {
                Debug.LogWarning("[MapView] Build: MapData null, chizilmadi.");
                return;
            }

            Material fill = CreateMaterial("MapFillMaterial");
            Material plain = CreateMaterial("MapPlainMaterial");
            if (fill == null || plain == null)
            {
                MapSpriteSet.SafeDestroy(fill);
                MapSpriteSet.SafeDestroy(plain);
                return;
            }

            data = mapData;
            sprites = new MapSpriteSet(mapData.Seed);
            fill.mainTexture = sprites.TerrainTexture;
            fillMaterial = fill;
            plainMaterial = plain;

            mapRoot = new GameObject("MapRoot");
            mapRoot.transform.SetParent(transform, false);

            mapSize = new Vector2((float)data.Width, (float)data.Height);
            mapHalf = mapSize * 0.5f;

            MapShapeWarp warp = new MapShapeWarp(mapHalf, data.Seed, warpAmplitude, warpFrequency, cornerRound, coastBoost);

            CreateOcean();
            CreateSunlight();

            for (int i = 0; i < data.Regions.Count; i++)
            {
                MapRegion region = data.Regions[i];
                if (region == null)
                {
                    continue;
                }

                BuildRegion(region, warp);
            }
        }

        /// <summary>Hamma chizilgan narsani va yaratilgan resurslarni o'chiradi.</summary>
        public void Clear()
        {
            if (mapRoot != null)
            {
                mapRoot.SetActive(false);
                MapSpriteSet.SafeDestroy(mapRoot);
                mapRoot = null;
            }

            for (int i = 0; i < meshes.Count; i++)
            {
                MapSpriteSet.SafeDestroy(meshes[i]);
            }

            meshes.Clear();
            visuals.Clear();

            if (fillMaterial != null)
            {
                MapSpriteSet.SafeDestroy(fillMaterial);
                fillMaterial = null;
            }

            if (plainMaterial != null)
            {
                MapSpriteSet.SafeDestroy(plainMaterial);
                plainMaterial = null;
            }

            if (sprites != null)
            {
                sprites.Dispose();
                sprites = null;
            }

            data = null;
        }

        /// <summary>Hudud egasini o'rnatadi (-1 = neytral) va rangini yangilaydi.</summary>
        public void SetOwner(int regionId, int ownerIndex)
        {
            RegionVisual v;
            if (!visuals.TryGetValue(regionId, out v))
            {
                return;
            }

            if (ownerIndex > 3 && (playerColors == null || ownerIndex >= playerColors.Length))
            {
                Debug.LogWarning("[MapView] " + ownerIndex + "-o'yinchi uchun rang berilmagan, neytral rang ishlatiladi.");
            }

            v.OwnerIndex = ownerIndex;
            ApplyColor(v, GetOwnerColor(ownerIndex));
        }

        /// <summary>Hududning rangini to'g'ridan-to'g'ri beradi (5-bosqichda silliq o'tish uchun).</summary>
        public void SetRegionColor(int regionId, Color color)
        {
            RegionVisual v;
            if (!visuals.TryGetValue(regionId, out v))
            {
                return;
            }

            ApplyColor(v, color);
        }

        /// <summary>Qal'a jonini nishonda raqam sifatida ko'rsatadi (0..999). Askar nuqtalari ham yangilanadi.</summary>
        public void SetHp(int regionId, int hp)
        {
            RegionVisual v;
            if (!visuals.TryGetValue(regionId, out v) || sprites == null)
            {
                return;
            }

            hp = Mathf.Clamp(hp, 0, 999);
            v.Hp = hp;

            string text = hp.ToString();
            float h = Mathf.Max(0.05f, badgeHeight);
            float heartH = h * Mathf.Max(heartHeightFactor, 0.72f);
            float digitH = h * Mathf.Max(digitHeightFactor, 0.68f);
            float digitW = digitH * sprites.DigitAspect;
            float digitGap = digitW * (digitSpacing - 0.30f); // rasm chetida bo'sh joy bor
            float digitsW = text.Length * digitW + (text.Length - 1) * digitGap;
            float pad = h * 0.32f;
            float innerGap = h * 0.18f;
            float total = pad + heartH + innerGap + digitsW + pad;
            float left = -total * 0.5f;
            Vector2 c = v.BadgePos;

            if (v.BadgeGlow != null)
            {
                v.BadgeGlow.transform.localPosition = new Vector3(c.x, c.y, 0f);
                v.BadgeGlow.transform.localScale = new Vector3(total * 1.7f, h * 2.3f, 1f);
            }

            PlaceSliced(v.BadgeRim, c, new Vector2(total + badgeRimThickness * 2f, h + badgeRimThickness * 2f));
            PlaceSliced(v.BadgePill, c, new Vector2(total, h));

            if (v.BadgeHeart != null)
            {
                v.BadgeHeart.transform.localPosition = new Vector3(c.x + left + pad + heartH * 0.5f, c.y, 0f);
                v.BadgeHeart.transform.localScale = new Vector3(heartH, heartH, 1f);
            }

            float digitStart = left + pad + heartH + innerGap + digitW * 0.5f;
            for (int i = 0; i < MaxDigits; i++)
            {
                SpriteRenderer r = v.Digits[i];
                if (r == null)
                {
                    continue;
                }

                if (i < text.Length)
                {
                    r.sprite = sprites.GetDigit(text[i] - '0');
                    r.color = digitColor;
                    r.transform.localPosition = new Vector3(c.x + digitStart + i * (digitW + digitGap), c.y, 0f);
                    r.transform.localScale = new Vector3(digitH, digitH, 1f);
                    r.enabled = true;
                }
                else
                {
                    r.enabled = false;
                }
            }

            UpdateDots(v);
        }

        // 4-8 ranglar (skinlar): binafsha, to'q sariq, qora, oltin, harbiy
        private static readonly Color[] skinColors =
        {
            new Color(0.58f, 0.30f, 0.90f, 1f),
            new Color(0.98f, 0.52f, 0.10f, 1f),
            new Color(0.22f, 0.23f, 0.28f, 1f),
            new Color(1f, 0.84f, 0.35f, 1f),
            new Color(0.48f, 0.50f, 0.27f, 1f)
        };

        public Color GetOwnerColor(int ownerIndex)
        {
            ownerIndex = PlayerProfile.ColorIndexOf(ownerIndex);
            if (ownerIndex >= 4 && ownerIndex - 4 < skinColors.Length)
            {
                return skinColors[ownerIndex - 4];
            }

            // Sahnada eski 3 ta rang saqlangan bo'lsa ham 4-o'yinchi sariq bo'ladi
            if (ownerIndex == 3 && (playerColors == null || playerColors.Length <= 3))
            {
                return new Color(0.95f, 0.78f, 0.15f, 1f);
            }

            if (ownerIndex < 0 || playerColors == null || ownerIndex >= playerColors.Length)
            {
                return neutralColor;
            }

            return playerColors[ownerIndex];
        }

        /// <summary>Qal'aning dunyo koordinatasi (askarlar chiqadigan nuqta uchun keyingi bosqichlarda kerak bo'ladi).</summary>
        public bool TryGetCastleWorldPosition(int regionId, out Vector3 worldPosition)
        {
            RegionVisual v;
            if (!visuals.TryGetValue(regionId, out v) || mapRoot == null)
            {
                worldPosition = Vector3.zero;
                return false;
            }

            worldPosition = mapRoot.transform.TransformPoint(new Vector3(v.CastlePos.x, v.CastlePos.y, 0f));
            return true;
        }

        // ------------------------------------------------------------ yaratish

        private void CreateOcean()
        {
            float w = Mathf.Max(1f, oceanSize.x) * 0.5f;
            float h = Mathf.Max(1f, oceanSize.y) * 0.5f;

            Mesh mesh = new Mesh();
            mesh.name = "Okean";
            mesh.vertices = new Vector3[]
            {
                new Vector3(-w, -h, 0f),
                new Vector3(-w, h, 0f),
                new Vector3(w, -h, 0f),
                new Vector3(w, h, 0f)
            };
            mesh.triangles = new int[] { 0, 1, 2, 2, 1, 3 };
            mesh.colors = new Color[] { oceanBottomColor, oceanTopColor, oceanBottomColor, oceanTopColor };
            mesh.RecalculateBounds();
            meshes.Add(mesh);

            CreateMeshObject("Okean", mapRoot.transform, mesh, plainMaterial, OrderOcean, Vector3.zero);
        }

        // chap tepadan tushayotgan iliq quyosh nuri (yer ustida, binolar ostida)
        private void CreateSunlight()
        {
            float size = Mathf.Max(mapSize.x, mapSize.y) * 1.1f;
            SpriteRenderer sun = CreateSprite("Quyosh", mapRoot.transform, sprites.Glow, OrderLight,
                new Vector3(-mapHalf.x * 0.45f, mapHalf.y * 0.45f, 0f), new Vector3(size, size, 1f), 0f);
            sun.color = new Color(1f, 0.93f, 0.72f, 0.22f);
        }

        private void BuildRegion(MapRegion region, MapShapeWarp warp)
        {
            if (region.Polygon == null || region.Polygon.Length < 3)
            {
                Debug.LogWarning("[MapView] Hudud " + region.Id + " ko'pburchagi yaroqsiz, o'tkazib yuborildi.");
                return;
            }

            // xarita nuqtalari -> markazlashtirilgan lokal koordinata -> bo'laklash -> deformatsiya
            Vector2[] poly = new Vector2[region.Polygon.Length];
            for (int i = 0; i < poly.Length; i++)
            {
                poly[i] = ToLocal(region.Polygon[i], mapHalf);
            }

            Vector2[] subdivided = MapShapeWarp.SubdividePolygon(poly, segmentLength);
            Vector2[] warped = new Vector2[subdivided.Length];
            for (int i = 0; i < subdivided.Length; i++)
            {
                warped[i] = warp.Apply(subdivided[i]);
            }

            Vector2[] landRing = PolygonOffset.Normalize(warped);
            Vector2[] ring = PolygonOffset.Inset(landRing, regionGap, 3f);
            if (ring.Length < 3)
            {
                Debug.LogWarning("[MapView] Hudud " + region.Id + " juda kichik, o'tkazib yuborildi.");
                return;
            }

            Vector2 center = PolygonOffset.Average(ring);
            Vector2 site = warp.Apply(ToLocal(region.Site, mapHalf));

            RegionVisual v = new RegionVisual();
            v.Id = region.Id;
            v.SitePos = site;
            v.CastlePos = site + castleOffset;
            if (BaseSprite(-1) != null)
            {
                // baza hududning eng keng joyining o'rtasiga qo'yiladi
                float room;
                site = DeepestPoint(ring, out room);
                v.SitePos = site;
                v.CastlePos = site;
                // hudud tor bo'lsa, baza ham kichrayadi
                v.BaseSize = Mathf.Clamp(room * 1.75f, 1.1f, baseArtSize * 0.82f);
            }
            // qiya kamerada nishon baza rasmini yopmasligi uchun biroz balandroq
            v.BadgePos = site + (BaseSprite(-1) != null ? new Vector2(0f, v.BaseSize * 0.80f) : badgeOffset);

            GameObject rootGo = new GameObject("Hudud_" + region.Id);
            rootGo.transform.SetParent(mapRoot.transform, false);
            v.Root = rootGo.transform;

            // qirg'oq suvi va ko'pik (ichki chegaralarda qo'shni hudud ularni yopib turadi)
            CreateWaterLayer(v.Root, landRing, water1Expand, water1Color, OrderWater1, "Suv1");
            CreateWaterLayer(v.Root, landRing, water2Expand, water2Color, OrderWater2, "Suv2");
            CreateWaterLayer(v.Root, landRing, foamExpand, foamColor, OrderFoam, "Kopik");
            CreateCliff(v.Root, landRing);

            // soya
            Mesh shadowMesh = CreateFanMesh("HududSoya_" + region.Id, ring, center, false);
            Color[] shadowColors = new Color[ring.Length + 1];
            for (int i = 0; i < shadowColors.Length; i++)
            {
                shadowColors[i] = new Color(0f, 0f, 0f, shadowAlpha);
            }

            shadowMesh.colors = shadowColors;
            CreateMeshObject("Soya", v.Root, shadowMesh, plainMaterial, OrderShadow, new Vector3(0f, shadowOffsetY, 0f));

            // yer (to'ldirma), tekstura bilan
            v.FillMesh = CreateFanMesh("HududFill_" + region.Id, ring, center, true);
            v.FillColors = new Color[ring.Length + 1];
            CreateMeshObject("Fill", v.Root, v.FillMesh, fillMaterial, OrderFill, Vector3.zero);

            // chegara: keng yorug'lik, o'rta yorug'lik va yupqa yorqin chiziq
            for (int i = 0; i < ring.Length; i++)
            {
                Vector2 a = ring[i];
                Vector2 b = ring[(i + 1) % ring.Length];
                Vector2 d = b - a;
                float len = d.magnitude;
                if (len < 1e-4f)
                {
                    continue;
                }

                float angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
                Vector3 mid = (a + b) * 0.5f;

                v.GlowWides.Add(CreateSprite(
                    "GlowKeng", v.Root, sprites.SoftLine, OrderGlowWide, mid,
                    new Vector3(len + glowWideThickness * 0.5f, glowWideThickness, 1f), angle));
                v.Glows.Add(CreateSprite(
                    "Glow", v.Root, sprites.SoftLine, OrderGlow, mid,
                    new Vector3(len + glowThickness * 0.5f, glowThickness, 1f), angle));
                v.Cores.Add(CreateSprite(
                    "Chegara", v.Root, sprites.WhitePixel, OrderBorder, mid,
                    new Vector3(len + borderThickness, borderThickness, 1f), angle));
            }

            CreateTrees(v, ring);

            // baza atrofidagi yumshoq nur
            float spot = (v.BaseSize > 0f ? v.BaseSize : castleSize) * 2.1f;
            SpriteRenderer light = CreateSprite("Nur", v.Root, sprites.Glow, OrderLight,
                new Vector3(v.CastlePos.x, v.CastlePos.y, 0f), new Vector3(spot, spot * 0.8f, 1f), 0f);
            light.color = new Color(1f, 0.95f, 0.80f, 0.26f);

            // qal'a (soya + o'zi)
            Sprite art = BaseSprite(-1);
            float size = art != null ? v.BaseSize : castleSize;
            Vector3 castleScale = new Vector3(size, size, 1f);
            v.CastleShadow = CreateSprite(
                "QalaSoya", v.Root, art != null ? art : sprites.Castle, OrderCastleShadow,
                new Vector3(v.CastlePos.x, v.CastlePos.y + castleShadowOffsetY, 0f), castleScale, 0f);
            v.CastleShadow.color = new Color(0f, 0f, 0f, castleShadowAlpha);
            if (art != null)
            {
                v.CastleShadow.sprite = SoftShadow();
                v.CastleShadow.color = new Color(0f, 0f, 0f, 0.42f);
                v.CastleShadow.transform.localPosition = new Vector3(v.CastlePos.x + 0.3f, v.CastlePos.y - 0.45f, 0f);
                v.CastleShadow.transform.localScale = new Vector3(size * 1.1f, size * 0.7f, 1f);
            }
            v.Castle = CreateSprite(
                "Qala", v.Root, art != null ? art : sprites.Castle, OrderCastle,
                new Vector3(v.CastlePos.x, v.CastlePos.y, 0f), castleScale, 0f);
            Stand(v.Castle);

            // askar nuqtalari
            for (int i = 0; i < MaxDots; i++)
            {
                v.Dots[i] = CreateSprite("Nuqta_" + i, v.Root, sprites.Dot, OrderDots, Vector3.zero, Vector3.one, 0f);
                v.Dots[i].enabled = false;
            }

            // jon nishoni: rim, kapsula, yurak, raqamlar
            v.BadgeGlow = CreateSprite("NishonNur", v.Root, sprites.Glow, OrderBadgeGlow, Vector3.zero, Vector3.one, 0f);
            Stand(v.BadgeGlow);
            v.BadgeRim = CreateSprite("NishonRim", v.Root, sprites.Panel, OrderBadgeRim, Vector3.zero, Vector3.one, 0f);
            v.BadgeRim.drawMode = SpriteDrawMode.Sliced;
            v.BadgePill = CreateSprite("Nishon", v.Root, sprites.Panel, OrderBadgePill, Vector3.zero, Vector3.one, 0f);
            v.BadgePill.drawMode = SpriteDrawMode.Sliced;
            v.BadgePill.color = new Color(badgeColor.r, badgeColor.g, badgeColor.b, 0.98f);
            v.BadgeHeart = CreateSprite("Yurak", v.Root, sprites.Heart, OrderBadgeHeart, Vector3.zero, Vector3.one, 0f);

            for (int i = 0; i < MaxDigits; i++)
            {
                v.Digits[i] = CreateSprite("Raqam_" + i, v.Root, sprites.GetDigit(0), OrderDigit, Vector3.zero, Vector3.one, 0f);
                v.Digits[i].enabled = false;
                Stand(v.Digits[i]);
            }

            Stand(v.BadgeRim);
            Stand(v.BadgePill);
            Stand(v.BadgeHeart);

            visuals[v.Id] = v;
            ApplyColor(v, neutralColor);
            SetHp(v.Id, v.Hp);
        }

        private readonly Sprite[] baseSprites = new Sprite[10];

        /// <summary>-1 = neytral, 0-3 = o'yinchilar. Rasm topilmasa null (eski qal'a chiziladi).</summary>
        private Sprite BaseSprite(int owner)
        {
            owner = PlayerProfile.ColorIndexOf(owner);
            int index = owner >= 0 && owner <= 8 ? owner + 1 : 0;
            if (baseSprites[index] == null)
            {
                string file = index == 0 ? "Bases/base_neutral" : "Bases/base_" + (index - 1);
                Texture2D texture = Resources.Load<Texture2D>(file);
                if (texture != null)
                {
                    baseSprites[index] = Sprite.Create(
                        texture, new Rect(0f, 0f, texture.width, texture.height),
                        new Vector2(0.5f, 0.5f), texture.width);
                }
            }

            return baseSprites[index];
        }

        private const float CliffDepth = 1.2f;   // orolning dengizdan balandligi

        /// <summary>
        /// Qirg'oqdan pastga (dengizga) tushadigan haqiqiy 3D qoya devori. Kamera qiya bo'lgani uchun
        /// devor hajm bo'lib ko'rinadi. Janubga qaragan tomonlar ko'rinadi, yorug'lik chap tomondan.
        /// </summary>
        private void CreateCliff(Transform parent, Vector2[] landRing)
        {
            Vector2[] edge = PolygonOffset.Expand(landRing, foamExpand, 3f);
            int n = edge.Length;
            if (n < 3)
            {
                return;
            }

            // halqaning aylanish yo'nalishi: tashqi normalni to'g'ri topish uchun
            float area = 0f;
            for (int i = 0; i < n; i++)
            {
                Vector2 p = edge[i];
                Vector2 q = edge[(i + 1) % n];
                area += p.x * q.y - q.x * p.y;
            }

            float turn = area > 0f ? 1f : -1f;

            // uzoqdagi devorlar avval chiziladi, yaqindagilari ustiga tushadi
            var order = new List<int>(n);
            for (int i = 0; i < n; i++)
            {
                order.Add(i);
            }

            order.Sort((x, y) => (edge[y].y + edge[(y + 1) % n].y).CompareTo(edge[x].y + edge[(x + 1) % n].y));

            var vertices = new List<Vector3>();
            var colors = new List<Color>();
            var triangles = new List<int>();
            Color light = new Color(0.56f, 0.47f, 0.36f, 1f);
            Color dark = new Color(0.20f, 0.16f, 0.15f, 1f);
            float[] levels = { 0f, 0.12f, 0.55f, 1f };

            foreach (int i in order)
            {
                Vector2 p = edge[i];
                Vector2 q = edge[(i + 1) % n];
                Vector2 dir = (q - p).normalized;
                Vector2 normal = new Vector2(dir.y, -dir.x) * turn;
                float lit = Mathf.Clamp01(0.5f - normal.x * 0.5f);
                // tosh qatlamlari bir xil ko'rinmasligi uchun kichik farq
                float noise = 0.85f + 0.3f * Mathf.PerlinNoise(p.x * 3.1f, p.y * 3.1f);
                Color side = Color.Lerp(dark, light, lit) * noise;
                side.a = 1f;

                // uch qatlam: tepada o't cheti, o'rtada tosh, pastda suv yonidagi qora tosh
                Color[] top = { new Color(0.24f, 0.40f, 0.18f, 1f), side, side * 0.75f };
                Color[] bottom = { new Color(0.20f, 0.32f, 0.15f, 1f), side * 0.80f, side * 0.45f };

                for (int k = 0; k < 3; k++)
                {
                    int start = vertices.Count;
                    float z0 = levels[k] * CliffDepth;
                    float z1 = levels[k + 1] * CliffDepth;
                    vertices.Add(new Vector3(p.x, p.y, z0));
                    vertices.Add(new Vector3(q.x, q.y, z0));
                    vertices.Add(new Vector3(q.x, q.y, z1));
                    vertices.Add(new Vector3(p.x, p.y, z1));

                    Color c0 = top[k];
                    Color c1 = bottom[k];
                    c0.a = 1f;
                    c1.a = 1f;
                    colors.Add(c0);
                    colors.Add(c0);
                    colors.Add(c1);
                    colors.Add(c1);

                    triangles.Add(start);
                    triangles.Add(start + 1);
                    triangles.Add(start + 2);
                    triangles.Add(start);
                    triangles.Add(start + 2);
                    triangles.Add(start + 3);
                }
            }

            Mesh mesh = new Mesh();
            mesh.name = "Qoya_Mesh";
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.uv = new Vector2[vertices.Count];
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            meshes.Add(mesh);
            CreateMeshObject("Qoya", parent, mesh, plainMaterial, OrderCliffHigh, Vector3.zero);
        }

        private static Sprite softShadow;

        /// <summary>Yerga tushadigan yumshoq dumaloq soya (narsa yerda turgandek ko'rinadi).</summary>
        private static Sprite SoftShadow()
        {
            if (softShadow == null)
            {
                const int size = 64;
                Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                texture.wrapMode = TextureWrapMode.Clamp;
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float dx = (x + 0.5f) / size * 2f - 1f;
                        float dy = (y + 0.5f) / size * 2f - 1f;
                        float alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1f - Mathf.Sqrt(dx * dx + dy * dy)) * 2f));
                        texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                    }
                }

                texture.Apply();
                softShadow = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
            }

            return softShadow;
        }

        private void CreateWaterLayer(Transform parent, Vector2[] landRing, float expand, Color color, int order, string layerName)
        {
            // dengiz sathidagi halqalar tor bo'ladi: devor tagida ko'pik va biroz sayoz suv
            if (order == OrderWater1)
            {
                expand = foamExpand + 0.40f;
                color = new Color(0.11f, 0.35f, 0.56f, 1f);
            }
            else if (order == OrderWater2)
            {
                expand = foamExpand + 0.10f;
                color = new Color(0.45f, 0.70f, 0.85f, 1f);
            }

            Vector2[] outer = PolygonOffset.Expand(landRing, expand, 1.5f);
            if (outer.Length < 3)
            {
                return;
            }

            Mesh mesh = CreateFanMesh(layerName + "_Mesh", outer, PolygonOffset.Average(outer), false);
            Color[] colors = new Color[outer.Length + 1];
            for (int i = 0; i < colors.Length; i++)
            {
                colors[i] = color;
            }

            mesh.colors = colors;
            // suv qatlamlari dengiz sathida (orolning tagida) yotadi
            float depth = order == OrderWater1 || order == OrderWater2 ? CliffDepth : 0f;
            CreateMeshObject(layerName, parent, mesh, plainMaterial, order, new Vector3(0f, 0f, depth));
        }

        private void CreateTrees(RegionVisual v, Vector2[] ring)
        {
            if (treesPerArea <= 0f || maxTreesPerRegion <= 0 || treeSize <= 0f)
            {
                return;
            }

            Vector2[] inner = PolygonOffset.Inset(ring, treeEdgeMargin, 3f);
            if (inner.Length < 3)
            {
                return;
            }

            float area = Mathf.Abs(PolygonOffset.SignedArea(ring));
            int target = Mathf.Min(maxTreesPerRegion, Mathf.RoundToInt(area * treesPerArea));
            if (target <= 0)
            {
                return;
            }

            Vector2 min = inner[0];
            Vector2 max = inner[0];
            for (int i = 1; i < inner.Length; i++)
            {
                min = Vector2.Min(min, inner[i]);
                max = Vector2.Max(max, inner[i]);
            }

            System.Random rng = new System.Random((data.Seed * 7919) ^ (v.Id * 104729 + 13));
            Vector2 clearCenter = v.SitePos + treeClearOffset;
            float rx = Mathf.Max(0.01f, treeClearRadii.x) * 1.5f;   // bazaga daraxt tegmasin
            float ry = Mathf.Max(0.01f, treeClearRadii.y) * 1.25f;

            int placed = 0;
            int attempts = 0;
            while (placed < target && attempts < target * 25)
            {
                attempts++;
                Vector2 pt = new Vector2(
                    Mathf.Lerp(min.x, max.x, (float)rng.NextDouble()),
                    Mathf.Lerp(min.y, max.y, (float)rng.NextDouble()));

                if (!PolygonOffset.Contains(inner, pt))
                {
                    continue;
                }

                float dx = (pt.x - clearCenter.x) / rx;
                float dy = (pt.y - clearCenter.y) / ry;
                if (dx * dx + dy * dy < 1f)
                {
                    continue;
                }

                float size = treeSize * (0.8f + 0.4f * (float)rng.NextDouble());
                SpriteRenderer tree = CreateSprite(
                    "Daraxt", v.Root, sprites.Tree, OrderTrees,
                    new Vector3(pt.x, pt.y + size * 0.45f, 0f), new Vector3(size, size, 1f), 0f);

                Stand(tree);

                // daraxt soyasi yerda yotadi
                SpriteRenderer shade = CreateSprite(
                    "DaraxtSoya", v.Root, SoftShadow(), OrderCastleShadow - 2,
                    new Vector3(pt.x + size * 0.35f, pt.y, 0f), new Vector3(size * 0.95f, size * 0.55f, 1f), 0f);
                shade.color = new Color(0f, 0f, 0f, 0.35f);
                v.Trees.Add(tree);
                v.TreeVariance.Add(0.85f + 0.3f * (float)rng.NextDouble());
                placed++;
            }
        }

        private Mesh CreateFanMesh(string meshName, Vector2[] ring, Vector2 center, bool withUv)
        {
            int n = ring.Length;
            Vector3[] vertices = new Vector3[n + 1];
            int[] triangles = new int[n * 3];

            vertices[0] = center;
            for (int i = 0; i < n; i++)
            {
                vertices[i + 1] = ring[i];
            }

            // ring CCW, shuning uchun (0, next, i) uchburchagi soat strelkasi bo'yicha (old tomon)
            for (int i = 0; i < n; i++)
            {
                int next = (i + 1) % n;
                triangles[i * 3] = 0;
                triangles[i * 3 + 1] = next + 1;
                triangles[i * 3 + 2] = i + 1;
            }

            Mesh mesh = new Mesh();
            mesh.name = meshName;
            mesh.vertices = vertices;
            mesh.triangles = triangles;

            if (withUv)
            {
                Vector2[] uvs = new Vector2[n + 1];
                for (int i = 0; i <= n; i++)
                {
                    uvs[i] = ToUv(new Vector2(vertices[i].x, vertices[i].y));
                }

                mesh.uv = uvs;
            }

            mesh.RecalculateBounds();
            meshes.Add(mesh);
            return mesh;
        }

        private Vector2 ToUv(Vector2 p)
        {
            float w = Mathf.Max(0.01f, mapSize.x);
            float h = Mathf.Max(0.01f, mapSize.y);
            return new Vector2((p.x + mapHalf.x) / w, (p.y + mapHalf.y) / h);
        }

        private MeshRenderer CreateMeshObject(string objectName, Transform parent, Mesh mesh, Material mat, int order, Vector3 localPosition)
        {
            GameObject go = new GameObject(objectName);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;

            MeshFilter filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;

            MeshRenderer renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            renderer.sortingOrder = sortingOrderBase + order;
            return renderer;
        }

        private SpriteRenderer CreateSprite(
            string objectName, Transform parent, Sprite sprite, int order,
            Vector3 localPosition, Vector3 localScale, float rotationZ)
        {
            GameObject go = new GameObject(objectName);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = Quaternion.Euler(0f, 0f, rotationZ);
            go.transform.localScale = localScale;

            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = sortingOrderBase + order;
            return renderer;
        }

        /// <summary>
        /// Ko'pburchak ichida chetlardan eng uzoq nuqta. radius = o'sha nuqtadan chetgacha masofa.
        /// </summary>
        private static Vector2 DeepestPoint(Vector2[] ring, out float radius)
        {
            Vector2 min = ring[0];
            Vector2 max = ring[0];
            for (int i = 1; i < ring.Length; i++)
            {
                min = Vector2.Min(min, ring[i]);
                max = Vector2.Max(max, ring[i]);
            }

            Vector2 middle = PolygonOffset.Average(ring);
            Vector2 best = middle;
            float bestScore = float.MinValue;
            radius = 0f;
            const int steps = 32;

            for (int x = 0; x <= steps; x++)
            {
                for (int y = 0; y <= steps; y++)
                {
                    Vector2 p = new Vector2(
                        Mathf.Lerp(min.x, max.x, x / (float)steps),
                        Mathf.Lerp(min.y, max.y, y / (float)steps));
                    if (!PolygonOffset.Contains(ring, p))
                    {
                        continue;
                    }

                    float nearest = float.MaxValue;
                    for (int i = 0; i < ring.Length; i++)
                    {
                        Vector2 a = ring[i];
                        Vector2 ab = ring[(i + 1) % ring.Length] - a;
                        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(0.000001f, ab.sqrMagnitude));
                        nearest = Mathf.Min(nearest, (p - a - ab * t).magnitude);
                    }

                    // teng bo'lsa, hudud markaziga yaqini tanlanadi
                    float score = nearest - (p - middle).magnitude * 0.15f;
                    if (score > bestScore)
                    {
                        bestScore = score;
                        best = p;
                        radius = nearest;
                    }
                }
            }

            return best;
        }

        /// <summary>Rasmni yerdan "turg'azadi": qiya kameraga to'g'ri qaraydi (2.5D).</summary>
        private static void Stand(SpriteRenderer renderer)
        {
            renderer.transform.rotation = MapCameraFitter.Billboard;
        }

        private static void PlaceSliced(SpriteRenderer renderer, Vector2 center, Vector2 size)
        {
            if (renderer == null)
            {
                return;
            }

            renderer.transform.localPosition = new Vector3(center.x, center.y, 0f);
            renderer.size = size;
        }

        private Material CreateMaterial(string materialName)
        {
            if (meshMaterialOverride != null)
            {
                Material copy = new Material(meshMaterialOverride);
                copy.name = materialName;
                return copy;
            }

            string[] shaderNames =
            {
                "Sprites/Default",
                "Universal Render Pipeline/2D/Sprite-Unlit-Default"
            };

            for (int i = 0; i < shaderNames.Length; i++)
            {
                Shader shader = Shader.Find(shaderNames[i]);
                if (shader != null)
                {
                    Material m = new Material(shader);
                    m.name = materialName;
                    return m;
                }
            }

            Debug.LogError("[MapView] Mos shader topilmadi. MapView'dagi 'Mesh Material Override' maydoniga vertex rangini qo'llab-quvvatlaydigan material bering.");
            return null;
        }

        // ------------------------------------------------------------ dinamik qismlar

        private void UpdateDots(RegionVisual v)
        {
            // Baza rasmi ostida nuqtalar ko'rinmaydi, shuning uchun o'chiriladi
            int perHp = BaseSprite(-1) != null ? 0 : Mathf.Max(0, garrisonDotsPerHp);
            int count = Mathf.Clamp(v.Hp * perHp, 0, MaxDots);
            Vector2 center = v.SitePos + dotArcCenter;

            // askar rasmi bo'lsa, nuqtalar o'rniga baza oldida garnizon turadi (ko'pi 6 ta)
            Sprite soldier = UnitArt.Soldier(v.OwnerIndex);
            if (soldier != null)
            {
                count = Mathf.Clamp(v.Hp, 0, 6);
            }

            for (int i = 0; i < MaxDots; i++)
            {
                SpriteRenderer r = v.Dots[i];
                if (r == null)
                {
                    continue;
                }

                if (i < count)
                {
                    float t = (i + 0.5f) / count;
                    float angle = Mathf.Lerp(200f, 340f, t) * Mathf.Deg2Rad;
                    Vector2 pos = center + new Vector2(Mathf.Cos(angle) * dotArcRadii.x, Mathf.Sin(angle) * dotArcRadii.y);
                    r.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
                    r.transform.localScale = new Vector3(dotSize, dotSize, 1f);
                    r.enabled = true;

                    if (soldier != null)
                    {
                        float x = count > 1 ? Mathf.Lerp(-0.14f, 0.14f, i / (float)(count - 1)) * (count - 1) : 0f;
                        float y = -0.82f - (i % 2) * 0.10f;
                        r.sprite = soldier;
                        r.color = Color.white;
                        r.sortingOrder = sortingOrderBase + OrderDots + (i % 2);
                        r.transform.localPosition = new Vector3(v.CastlePos.x + x, v.CastlePos.y + y, 0f);
                        r.transform.localScale = new Vector3(0.45f, 0.45f, 1f);
                        Stand(r);
                    }
                }
                else
                {
                    r.enabled = false;
                }
            }
        }

        // ------------------------------------------------------------ rang

        private void ApplyColor(RegionVisual v, Color c)
        {
            v.BaseColor = c;
            float glowK = v.OwnerIndex >= 0 ? 1f : neutralGlowFactor;

            if (v.FillMesh != null && v.FillColors != null && v.FillColors.Length > 0)
            {
                v.FillColors[0] = Scale(c, fillCenterBrightness * 1.08f);
                Color rim = Scale(c, fillEdgeBrightness);
                for (int i = 1; i < v.FillColors.Length; i++)
                {
                    v.FillColors[i] = rim;
                }

                v.FillMesh.colors = v.FillColors;
            }

            Color core = Color.Lerp(c, Color.white, borderBrightness);
            core.a = 1f;
            for (int i = 0; i < v.Cores.Count; i++)
            {
                if (v.Cores[i] != null)
                {
                    v.Cores[i].color = core;
                }
            }

            Color glow = Color.Lerp(c, Color.white, 0.25f);
            glow.a = glowAlpha * glowK;
            for (int i = 0; i < v.Glows.Count; i++)
            {
                if (v.Glows[i] != null)
                {
                    v.Glows[i].color = glow;
                }
            }

            Color glowWide = Color.Lerp(c, Color.white, 0.10f);
            glowWide.a = glowWideAlpha * glowK;
            for (int i = 0; i < v.GlowWides.Count; i++)
            {
                if (v.GlowWides[i] != null)
                {
                    v.GlowWides[i].color = glowWide;
                }
            }

            Color treeBase = Color.Lerp(Scale(c, 0.40f), forestColor, 0.6f);
            for (int i = 0; i < v.Trees.Count; i++)
            {
                if (v.Trees[i] != null)
                {
                    v.Trees[i].color = Scale(treeBase, v.TreeVariance[i]);
                }
            }

            if (v.Castle != null)
            {
                Color castle = Color.Lerp(c, Color.white, castleBrightness);
                castle.a = 1f;
                v.Castle.color = castle;

                // Baza rasmi bo'lsa, egasiga mos rangdagisi qo'yiladi
                Sprite art = BaseSprite(v.OwnerIndex);
                if (art != null)
                {
                    v.Castle.sprite = art;
                    v.Castle.color = Color.white;
                }
            }

            Color light = Color.Lerp(c, Color.white, 0.35f);
            if (v.BadgeRim != null)
            {
                Color rimColor = light;
                rimColor.a = 0.95f;
                v.BadgeRim.color = rimColor;
            }

            if (v.BadgeGlow != null)
            {
                Color halo = Color.Lerp(c, Color.white, 0.2f);
                halo.a = v.OwnerIndex >= 0 ? 0.75f : 0f; // faqat egallangan hudud nishoni porlaydi
                v.BadgeGlow.color = halo;
            }

            if (v.BadgeHeart != null)
            {
                Color heart = heartUsesOwnerColor ? Color.Lerp(c, Color.white, v.OwnerIndex >= 0 ? 0.15f : 0.75f) : heartColor;
                heart.a = 1f;
                v.BadgeHeart.color = heart;
            }

            Color dot = Color.Lerp(c, Color.white, dotBrightness);
            dot.a = 1f;
            for (int i = 0; i < v.Dots.Length; i++)
            {
                if (v.Dots[i] != null)
                {
                    v.Dots[i].color = dot;
                }
            }

            // rang o'zgarganda garnizon ham yangilanadi
            UpdateDots(v);
        }

        private static Color Scale(Color c, float k)
        {
            return new Color(Mathf.Clamp01(c.r * k), Mathf.Clamp01(c.g * k), Mathf.Clamp01(c.b * k), 1f);
        }

        /// <summary>
        /// Xarita nuqtasini (burchakdan boshlanadigan) MapView'ning lokal koordinatasiga o'giradi (markazlashtirilgan).
        /// MapPoint maydonlari X/Y deb olingan. Agar sizda x/y bo'lsa, faqat shu yerni o'zgartiring.
        /// </summary>
        private static Vector2 ToLocal(MapPoint p, Vector2 half)
        {
            return new Vector2((float)p.X - half.x, (float)p.Y - half.y);
        }
    }
}