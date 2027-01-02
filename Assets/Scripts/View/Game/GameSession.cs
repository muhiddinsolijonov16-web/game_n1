using System.Collections.Generic;
using Game.Core;
using Game.Core.Net;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Game.View
{
    /// <summary>
    /// O'yin sessiyasi: xarita yaratadi, uni GameSimulation'ga ulaydi, simulyatsiyani yuritadi,
    /// har kadrda egasi va jonni xaritaga yetkazadi (rang silliq o'zgaradi), yo'ldagi askarlarni bir qatorda chizadi
    /// va sudrab askar yuborishni boshqaradi. Qal'aning joni = undagi askarlar soni: qal'a o'zi askar chiqaradi (jon o'sadi),
    /// askar yuborilganda jon kamayadi.
    /// HUD hozircha vaqtinchalik (OnGUI), 7-bosqichda almashtiriladi.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed partial class GameSession : MonoBehaviour
    {
        // ------------------------------------------------------------ sozlamalar

        [Header("Bog'lanishlar (bo'sh bo'lsa avtomatik topiladi)")]
        [SerializeField] private MapView mapView;
        [SerializeField] private MapCameraFitter cameraFitter;

        [Header("Xarita")]
        [SerializeField] private int seed = 12345;

        [Header("O'yin qoidalari (GameConfig)")]
        [SerializeField] private int ticksPerSecond = 20;
        [SerializeField] private float matchSeconds = 180f;
        [Tooltip("Har bir o'yinchi qal'asi shuncha soniyada +1 jon (askar) chiqaradi.")]
        [SerializeField] private float spawnIntervalSeconds = 2f;
        [Tooltip("Faqat 'Soldier Speed' 0 bo'lganda ishlatiladi.")]
        [SerializeField] private float travelSeconds = 1.5f;
        [SerializeField] private int startHp = 3;
        [SerializeField] private int neutralHp = 2;
        [Tooltip("Qal'adagi jonning eng katta qiymati (to'lganda yangi askar chiqmaydi).")]
        [SerializeField] private int maxCastleHp = 20;
        [SerializeField] private int capturedHp = 2;

        [Header("Askar chiqarish")]
        [Tooltip("Askar yuborilganda qal'ada shuncha jon qoladi (qolgani bir qatorda chiqadi). Kamida 1.")]
        [SerializeField] private int keepHp = 1;
        [Tooltip("Askar tezligi (xarita birligi / soniya). 0 bo'lsa, yo'l vaqti 'Travel Seconds' ga teng.")]
        [SerializeField] private float soldierSpeed = 2.4f;
        [Tooltip("Qatordagi ikki askar orasidagi bo'sh joy (nechta askar sig'ishi). 2 = orasida 2 ta askar sig'adi.")]
        [SerializeField] private float gapInSoldiers = 2f;

        [Header("O'yinchi")]
        [Tooltip("Odam o'ynaydigan o'yinchi raqami (qolganlari bot).")]
        [SerializeField] private int humanPlayerId = 0;

        [Header("Boshqaruv")]
        [Tooltip("Sudrashni boshlash uchun qal'aga qancha yaqin bosish kerak (xarita birligida).")]
        [SerializeField] private float pickRadius = 1.6f;
        [Tooltip("Qo'yib yuborganda nishon hudud qal'asiga eng ko'pi bilan qancha uzoqlikda bo'lishi mumkin.")]
        [SerializeField] private float dropRadius = 2.0f;
        [SerializeField] private float arrowThickness = 0.10f;
        [SerializeField] private float arrowHeadSize = 0.5f;
        [SerializeField] private Color arrowFreeColor = new Color(1f, 1f, 1f, 0.6f);
        [SerializeField] private Color arrowInvalidColor = new Color(1f, 0.30f, 0.30f, 0.9f);
        [SerializeField] private int arrowSortingOrder = 20;

        [Header("Askarlar")]
        [Tooltip("Yo'lning egriligi (masofaga nisbatan). 0 = to'g'ri chiziq.")]
        [SerializeField] private float pathCurvature = 0.12f;
        [SerializeField] private float soldierSize = 0.34f;
        [Tooltip("Yurganda sakrash balandligi. 0 = tekis yuradi.")]
        [SerializeField] private float soldierBobHeight = 0.04f;
        [SerializeField] private float soldierBobFrequency = 6f;
        [SerializeField] private int soldierSortingOrder = 8;

        [Header("Animatsiya")]
        [Tooltip("Hudud egasi o'zgarganda rang shuncha soniyada silliq almashadi.")]
        [SerializeField] private float colorFadeSeconds = 0.35f;
        [Tooltip("Bir kadrda simulyatsiyaga beriladigan eng katta vaqt (uzilishdan keyin sakrab ketmaslik uchun).")]
        [SerializeField] private float maxFrameSeconds = 0.25f;

        [Header("Vaqtinchalik yozuvlar (OnGUI)")]
        [SerializeField] private bool showHud = true;
        [SerializeField] private float hudFontScale = 0.026f;
        [SerializeField] private float toastSeconds = 1.2f;

        // ------------------------------------------------------------ holat

        private GameConfig config;
        private GameSimulation simulation;
        private readonly ArrivalSound arrivalSound = new ArrivalSound();
        private BotController bot;
        private MapData map;
        private Camera worldCamera;

        private Vector2[] anchors;
        private int[] shownOwner;
        private int[] shownHp;
        private Color[] shownColor;
        private Color[] tweenFrom;
        private Color[] tweenTo;
        private float[] tweenTime;

        private SoldierLayer soldierLayer;
        private DragArrow dragArrow;
        private DragController dragController;

        private string toastText = string.Empty;
        private float toastUntil;
        private GUIStyle centerStyle;
        private GUIStyle bigStyle;
        private GUIStyle buttonStyle;
        private GUIStyle toastStyle;
        private int styleFontSize = -1;

        private bool externalHud;
        private int level = 1;
        private bool resultSaved;
        private WeaponLayer weapons;

        /// <summary>Har yangi o'yinda oshadi (statistika bir o'yinni ikki marta yozmasin).</summary>
        public int MatchNumber { get; private set; }

        /// <summary>Shu o'yinda odam o'yinchi yuborgan askarlar soni.</summary>
        public int SoldiersSent { get; private set; }

        /// <summary>Kartasi bosib tanlangan qurol: otadigan qal'ani o'yinchi o'zi tanlaydi.</summary>
        public PlayerProfile.Weapon? Armed { get; private set; }

        /// <summary>Kartani bosganda qurol tanlanadi, qayta bosganda bekor bo'ladi.</summary>
        public void ToggleArmed(PlayerProfile.Weapon w)
        {
            if (Armed == w || !PlayerProfile.IsOpen(w) || !PlayerProfile.HasAmmo(w))
            {
                Armed = null;
                return;
            }

            Armed = w;
            ShowToast(L.F("{0} dan ko'p askari bor qal'adan nishonga torting", PlayerProfile.CostOf(w)));
        }

        public void Disarm() { Armed = null; }

        // Tanlangan qurol shu qal'adan shu nishonga ota oladimi
        private bool CanFire(PlayerProfile.Weapon w, int fromId, int toId)
        {
            List<Territory> list = simulation.State.Territories;
            Territory from = list[fromId];
            return from.OwnerId == humanPlayerId && from.Hp > PlayerProfile.CostOf(w)
                && list[toId].OwnerId != humanPlayerId
                && (w == PlayerProfile.Weapon.Rocket || from.IsNeighbor(toId));
        }

        private void Launch(PlayerProfile.Weapon weapon, int fromId, int toId)
        {
            if (IsOnlineMatch)
            {
                // askar ayirish va zarbani server bajaradi
                SendCommand(weapon == PlayerProfile.Weapon.Rocket ? CommandType.Rocket : CommandType.Tank, fromId, toId);
                Armed = null;
                return;
            }

            simulation.State.Territories[fromId].Hp -= PlayerProfile.CostOf(weapon);
            int damage = PlayerProfile.DamageOf(weapon);
            GameSimulation match = simulation;
            GameAudio.Play(weapon == PlayerProfile.Weapon.Rocket ? "rocket" : "tank");
            weapons.Launch(weapon == PlayerProfile.Weapon.Rocket, anchors[fromId], anchors[toId], ColorOfOwner(humanPlayerId),
                () =>
                {
                    GameAudio.Play("explosion");
                    GameAudio.Vibrate(80);
                    GameRules.ApplyStrike(match.State, config, humanPlayerId, toId, damage);
                });
            Armed = null;
        }

        /// <summary>Qurol tugmasi sudralayotganda qal'adan askar sudrash o'chiriladi.</summary>
        public bool WeaponDragging { get; set; }

        /// <summary>
        /// Ekrandagi nuqtaga qurol otish mumkinmi. Mumkin bo'lsa otadigan qal'a va nishon qaytadi,
        /// aks holda sababi 'reason' da bo'ladi. Qal'a o'zi tanlanadi: askari eng ko'pi.
        /// </summary>
        public bool TryAim(PlayerProfile.Weapon weapon, Vector2 screen, out int fromId, out int toId, out string reason)
        {
            fromId = toId = -1;
            reason = string.Empty;
            if (simulation == null || simulation.IsOver || Paused) return false;

            // kamera qiya: nur yer tekisligi (z = 0) bilan kesishtiriladi
            Ray ray = worldCamera.ScreenPointToRay(screen);
            Vector2 world = ray.GetPoint(-ray.origin.z / ray.direction.z);
            float best = dropRadius;
            for (int i = 0; i < anchors.Length; i++)
            {
                float distance = Vector2.Distance(world, anchors[i]);
                if (distance <= best) { best = distance; toId = i; }
            }

            List<Territory> list = simulation.State.Territories;
            if (toId < 0 || list[toId].OwnerId == humanPlayerId)
            {
                reason = "Raqib yoki neytral hududga tashlang";
                return false;
            }

            // tank quruqlikdan yuradi (faqat qo'shnidan), raketa istalgan qal'adan uchadi
            int cost = PlayerProfile.CostOf(weapon);
            for (int i = 0; i < list.Count; i++)
            {
                Territory t = list[i];
                if (t.OwnerId != humanPlayerId || t.Hp <= cost) continue;
                if (weapon == PlayerProfile.Weapon.Tank && !t.IsNeighbor(toId)) continue;
                if (fromId < 0 || t.Hp > list[fromId].Hp) fromId = i;
            }

            if (fromId >= 0) return true;
            reason = weapon == PlayerProfile.Weapon.Tank
                ? L.F("Qo'shni qal'ada kamida {0} askar kerak", cost + 1)
                : L.F("Bitta qal'ada kamida {0} askar kerak", cost + 1);
            return false;
        }

        /// <summary>Tugma qo'yib yuborilganda qurolni otadi.</summary>
        public void Fire(PlayerProfile.Weapon weapon, Vector2 screen)
        {
            if (!PlayerProfile.IsOpen(weapon) || !PlayerProfile.HasAmmo(weapon)) return;

            int fromId, toId;
            string reason;
            if (!TryAim(weapon, screen, out fromId, out toId, out reason))
            {
                if (reason.Length > 0) ShowToast(reason);
                return;
            }

            Launch(weapon, fromId, toId);
        }

        // ------------------------------------------------------------ tashqi UI uchun

        /// <summary>true bo'lsa, simulyatsiya, bot va boshqaruv to'xtab turadi (menyu ochiq).</summary>
        public bool Paused { get; set; }

        /// <summary>Hozirgi level raqami.</summary>
        public int Level { get { return level; } }

        /// <summary>Odam o'yinchi g'alaba qozondimi.</summary>
        public bool HumanWon
        {
            get { return IsOver && !HumanEliminated && WinnerId == humanPlayerId; }
        }

        /// <summary>Odam o'yinchi hamma hududini yo'qotdimi.</summary>
        public bool HumanEliminated
        {
            get
            {
                if (simulation == null) return false;
                return IsOnlineMatch ? simulation.State.Players[humanPlayerId].IsEliminated : simulation.IsHumanEliminated;
            }
        }

        public bool HasMatch { get { return simulation != null; } }
        public bool IsOver
        {
            get
            {
                // online'da o'yin tugaganini faqat server aytadi
                if (IsOnlineMatch) return Online == OnlineState.Finished;
                return simulation != null && simulation.IsOver;
            }
        }
        public float SecondsLeft { get { return simulation != null ? Mathf.Max(0f, simulation.SecondsLeft) : 0f; } }
        public int WinnerId
        {
            get
            {
                if (IsOnlineMatch) return onlineWinner;
                return simulation != null ? simulation.WinnerId : GameRules.NoWinner;
            }
        }
        public int HumanPlayerId { get { return humanPlayerId; } }
        public int PlayerCount { get { return simulation != null ? simulation.State.Players.Count : 0; } }

        /// <summary>Odam o'yinchining hamma qal'alaridagi jami askar.</summary>
        public int HumanSoldiers
        {
            get { return simulation != null ? GameRules.TotalHp(simulation.State, humanPlayerId) : 0; }
        }

        /// <summary>Hozir ko'rsatilishi kerak bo'lgan qisqa xabar (yo'q bo'lsa bo'sh).</summary>
        public string ToastText
        {
            get { return Time.unscaledTime < toastUntil ? toastText : string.Empty; }
        }

        /// <summary>O'yinchining xaritadagi ulushi (foizda).</summary>
        public int ControlPercent(int playerId)
        {
            return simulation != null ? GameRules.ControlPercent(simulation.State, playerId) : 0;
        }

        /// <summary>O'yinchi rangi (-1 = neytral).</summary>
        public Color PlayerColor(int playerId)
        {
            return ColorOfOwner(playerId);
        }

        /// <summary>Vaqtinchalik OnGUI yozuvlarini o'chiradi (haqiqiy UI ulanganda).</summary>
        public void UseExternalHud()
        {
            externalHud = true;
        }

        /// <summary>Berilgan levelni boshlaydi.</summary>
        public void StartLevel(int number)
        {
            level = Mathf.Max(1, number);
            toastUntil = 0f;
            StartMatch();
        }

        /// <summary>Hozirgi levelni boshidan boshlaydi.</summary>
        public void NewMatch()
        {
            StartLevel(level);
        }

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

            worldCamera = Camera.main;
            if (worldCamera == null)
            {
                worldCamera = FindFirstObjectByType<Camera>();
            }

            if (mapView == null || worldCamera == null)
            {
                Debug.LogError("[GameSession] MapView yoki kamera topilmadi. Tools > Xarita > 5-bosqich menyusidan foydalaning.");
                enabled = false;
                return;
            }

            StartLevel(LevelProgress.Unlocked);
        }

        private void Update()
        {
            PollOnline();
            if (simulation == null)
            {
                return;
            }

            float dt = Mathf.Min(Time.deltaTime, Mathf.Max(0.01f, maxFrameSeconds));
            if (IsOnlineMatch)
            {
                // online'da pauza yo'q va qoidalar serverda hisoblanadi
                weapons.Tick(dt);
            }
            else if (Paused)
            {
                if (dragController != null && dragController.IsDragging)
                {
                    dragController.Cancel();
                }
            }
            else
            {
                simulation.Tick(dt);
                bot.Update();
                if (!simulation.IsOver)
                {
                    weapons.Tick(dt);
                }
            }

            HandleZoom();
            SyncTerritories(dt);
            arrivalSound.Update(simulation);

            // Yutilgan bo'lsa, keyingi level bir marta ochiladi
            if (!resultSaved && simulation.IsOver)
            {
                resultSaved = true;
                if (HumanWon)
                {
                    LevelProgress.Complete(level);
                    PlayerProfile.RecordWin(level);
                }
            }

            if (soldierLayer != null)
            {
                soldierLayer.Sync(
                    simulation.State.Soldiers,
                    anchors,
                    IsOnlineMatch ? OnlineTickOffset() : simulation.TickFraction,
                    ColorOfOwner);
            }

            if (simulation.IsOver && dragController != null && dragController.IsDragging)
            {
                dragController.Cancel();
            }
        }

        private void OnDisable()
        {
            if (dragController != null)
            {
                dragController.Cancel();
            }
        }

        private void OnDestroy()
        {
            CloseClient();
            DisposeLayers();
        }

        // ------------------------------------------------------------ kattalashtirish

        private bool gesture; // ikki barmoq ishlatildi: hamma barmoq ko'tarilmaguncha askar yuborilmaydi
        private int gestureEndFrame = -1;

        // ikki barmoq: kattalashtirish va surish; kattalashtirilganda bitta barmoq bilan bo'sh joydan surish
        private void HandleZoom()
        {
            if (cameraFitter == null) return;
            if (simulation.IsOver) { cameraFitter.ResetZoom(); return; }
            if (Input.touchCount == 0 && gesture)
            {
                gesture = false;
                gestureEndFrame = Time.frameCount;
            }
            if (Paused || WeaponDragging) return;

            if (Input.touchCount >= 2)
            {
                gesture = true;
                if (dragController != null) dragController.Cancel();

                Touch a = Input.GetTouch(0), b = Input.GetTouch(1);
                Vector2 oldA = a.position - a.deltaPosition, oldB = b.position - b.deltaPosition;
                float oldGap = Vector2.Distance(oldA, oldB);
                float factor = oldGap > 1f ? Vector2.Distance(a.position, b.position) / oldGap : 1f;
                cameraFitter.ZoomAndPan((oldA + oldB) * 0.5f, (a.position + b.position) * 0.5f, factor);
            }
            else if (Input.touchCount == 1 && !gesture && cameraFitter.IsZoomed
                && (dragController == null || !dragController.IsDragging))
            {
                Touch t = Input.GetTouch(0);
                bool onUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(t.fingerId);
                if (t.phase == TouchPhase.Moved && !onUi)
                    cameraFitter.ZoomAndPan(t.position - t.deltaPosition, t.position, 1f);
            }
            else if (Input.mouseScrollDelta.y != 0f) // kompyuterda sinash uchun
            {
                Vector2 mouse = Input.mousePosition;
                cameraFitter.ZoomAndPan(mouse, mouse, Input.mouseScrollDelta.y > 0f ? 1.1f : 1f / 1.1f);
            }
        }

        // ------------------------------------------------------------ o'yinni boshlash

        /// <summary>Hozirgi level sozlamalari bilan o'yin boshlaydi.</summary>
        public void StartMatch()
        {
            DisposeLayers();
            simulation = null;
            CloseClient();
            onlineMatch = null;
            Online = OnlineState.Off;
            humanPlayerId = 0;
            PlayerProfile.LocalPlayer = 0;

            config = BuildConfig();
            LevelInfo info = LevelCatalog.Get(level);
            seed = info.Seed;
            resultSaved = false;
            map = MapGenerator.Generate(seed, new MapGenConfig
            {
                ForcedTerritoryCount = info.TerritoryCount,
                PlayerCount = 1 + info.BotCount
            });

            GameState state;
            try
            {
                state = MapStateBuilder.Build(map, config, humanPlayerId);
            }
            catch (System.Exception ex)
            {
                Debug.LogError("[GameSession] Holatni qurib bo'lmadi: " + ex.Message);
                return;
            }

            if (!state.IsValidPlayer(humanPlayerId))
            {
                humanPlayerId = 0;
            }

            // Boshlang'ich askar va sig'im: odamniki profildan, botlarniki levelga qarab
            foreach (Player player in state.Players)
                player.CapacityBonus = player.Id == humanPlayerId ? PlayerProfile.CapacityBonus : info.BotCapacityBonus;
            foreach (Territory territory in state.Territories)
            {
                if (territory.OwnerId == Territory.Neutral) continue;
                int bonus = territory.OwnerId == humanPlayerId ? PlayerProfile.BonusHp : info.BotStartBonus;
                territory.Hp = Mathf.Min(GameRules.MaxHpOf(state, config, territory.OwnerId), territory.Hp + bonus);
            }
            GameRules.SetNeutralToAverage(state);

            SetupView(state);
        }

        /// <summary>Tayyor holat uchun xarita, askarlar va boshqaruvni quradi (offline va online uchun bir xil).</summary>
        private bool SetupView(GameState state)
        {
            PlayerProfile.LockSkinForMatch();
            mapView.Build(map);
            if (!mapView.IsBuilt)
            {
                Debug.LogError("[GameSession] Xarita chizilmadi.");
                return false;
            }

            if (cameraFitter != null)
            {
                cameraFitter.SetMapSize((float)map.Width, (float)map.Height);
                cameraFitter.ResetZoom();
            }

            int count = state.Territories.Count;
            anchors = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                Vector3 world;
                if (!mapView.TryGetCastleWorldPosition(i, out world))
                {
                    Debug.LogError("[GameSession] " + i + "-hudud qal'asi topilmadi.");
                    return false;
                }

                anchors[i] = new Vector2(world.x, world.y);
            }

            shownOwner = new int[count];
            shownHp = new int[count];
            shownColor = new Color[count];
            tweenFrom = new Color[count];
            tweenTo = new Color[count];
            tweenTime = new float[count];

            for (int i = 0; i < count; i++)
            {
                Territory territory = state.Territories[i];
                shownOwner[i] = territory.OwnerId;
                shownHp[i] = territory.Hp;
                shownColor[i] = mapView.GetOwnerColor(territory.OwnerId);
                tweenTime[i] = -1f;

                mapView.SetOwner(i, territory.OwnerId);
                mapView.SetHp(i, territory.Hp);
            }

            simulation = new GameSimulation(config, state);
            MatchNumber++;
            SoldiersSent = 0;
            weapons = new WeaponLayer();
            WeaponDragging = false;
            Armed = null;
            LevelInfo botInfo = LevelCatalog.Get(level);
            bot = new BotController(simulation, config, botInfo.BotThinkSeconds, botInfo.BotSpeed, botInfo.BotCoordinated);

            soldierLayer = new SoldierLayer(
                transform, soldierSize, pathCurvature, soldierSortingOrder,
                soldierBobHeight, soldierBobFrequency);
            dragArrow = new DragArrow(transform, arrowThickness, arrowHeadSize, arrowSortingOrder);

            Color validColor = Color.Lerp(mapView.GetOwnerColor(humanPlayerId), Color.white, 0.5f);
            validColor.a = 0.95f;

            dragController = new DragController(
                worldCamera,
                anchors,
                pickRadius,
                dropRadius,
                pathCurvature,
                CanStartFrom,
                IsValidTarget,
                TrySend,
                null,
                dragArrow,
                arrowFreeColor,
                validColor,
                arrowInvalidColor);
            return true;
        }

        private GameConfig BuildConfig()
        {
            float size = Mathf.Max(0.05f, soldierSize);
            return new GameConfig
            {
                TicksPerSecond = Mathf.Max(1, ticksPerSecond),
                MatchSeconds = Mathf.Max(1f, matchSeconds),
                SpawnIntervalSeconds = Mathf.Max(0.05f, spawnIntervalSeconds),
                TravelSeconds = Mathf.Max(0.05f, travelSeconds),
                StartHp = Mathf.Max(1, startHp),
                NeutralHp = Mathf.Max(1, neutralHp),
                MaxHp = Mathf.Max(1, maxCastleHp),
                CapturedHp = Mathf.Max(1, capturedHp),
                KeepHp = Mathf.Max(1, keepHp),
                SoldierSpeed = Mathf.Max(0f, soldierSpeed) * 0.5f, // askarlar 2 baravar sekin yuradi
                SendGapDistance = size * (1f + Mathf.Max(0f, gapInSoldiers))
            };
        }

        private void DisposeLayers()
        {
            if (dragController != null)
            {
                dragController.Cancel();
                dragController = null;
            }

            if (dragArrow != null)
            {
                dragArrow.Dispose();
                dragArrow = null;
            }

            if (weapons != null)
            {
                weapons.Dispose();
                weapons = null;
            }

            if (soldierLayer != null)
            {
                soldierLayer.Dispose();
                soldierLayer = null;
            }
        }

        // ------------------------------------------------------------ ko'rinishni yangilash

        /// <summary>Simulyatsiya holatidagi egasi va jonni xaritaga yetkazadi, rang o'tishini yuritadi.</summary>
        private void SyncTerritories(float dt)
        {
            List<Territory> territories = simulation.State.Territories;
            int count = Mathf.Min(territories.Count, shownOwner.Length);
            float fade = Mathf.Max(0.001f, colorFadeSeconds);

            for (int i = 0; i < count; i++)
            {
                Territory territory = territories[i];

                if (territory.OwnerId != shownOwner[i])
                {
                    // hudud qo'ldan ketsa telefon titraydi (shownOwner - oldingi egasi)
                    if (shownOwner[i] == humanPlayerId && territory.OwnerId != humanPlayerId)
                    {
                        GameAudio.Vibrate(120);
                    }

                    shownOwner[i] = territory.OwnerId;
                    mapView.SetOwner(i, territory.OwnerId);
                    Color target = mapView.GetOwnerColor(territory.OwnerId);

                    if (colorFadeSeconds > 0.001f)
                    {
                        tweenFrom[i] = shownColor[i];
                        tweenTo[i] = target;
                        tweenTime[i] = 0f;
                        mapView.SetRegionColor(i, shownColor[i]);
                    }
                    else
                    {
                        shownColor[i] = target;
                        tweenTime[i] = -1f;
                    }
                }

                if (territory.Hp != shownHp[i])
                {
                    shownHp[i] = territory.Hp;
                    mapView.SetHp(i, territory.Hp);
                }

                if (tweenTime[i] >= 0f)
                {
                    tweenTime[i] += dt / fade;
                    float k = Mathf.Clamp01(tweenTime[i]);
                    float eased = k * k * (3f - 2f * k);
                    Color c = Color.Lerp(tweenFrom[i], tweenTo[i], eased);
                    shownColor[i] = c;
                    mapView.SetRegionColor(i, c);

                    if (tweenTime[i] >= 1f)
                    {
                        tweenTime[i] = -1f;
                    }
                }
            }
        }

        private Color ColorOfOwner(int ownerId)
        {
            return mapView != null ? mapView.GetOwnerColor(ownerId) : Color.white;
        }

        // ------------------------------------------------------------ boshqaruv qoidalari

        private bool CanStartFrom(int territoryId)
        {
            if (simulation == null || simulation.IsOver)
            {
                return false;
            }

            GameState state = simulation.State;
            return state.IsValidTerritory(territoryId) && state.Territories[territoryId].OwnerId == humanPlayerId;
        }

        /// <summary>Strelka rangi uchun: o'zimizning hududdan qo'shni hududga yo'nalish to'g'rimi.</summary>
        private bool IsValidTarget(int fromId, int toId)
        {
            if (simulation == null)
            {
                return false;
            }

            GameState state = simulation.State;
            if (!state.IsValidTerritory(fromId) || !state.IsValidTerritory(toId) || fromId == toId)
            {
                return false;
            }

            Territory from = state.Territories[fromId];
            if (Armed.HasValue) return CanFire(Armed.Value, fromId, toId);
            return from.OwnerId == humanPlayerId && from.IsNeighbor(toId);
        }

        private void TrySend(int fromId, int toId)
        {
            if (simulation == null || simulation.IsOver)
            {
                return;
            }

            GameState state = simulation.State;
            if (!state.IsValidTerritory(fromId))
            {
                return;
            }

            if (Armed.HasValue)
            {
                if (fromId != toId && state.IsValidTerritory(toId) && CanFire(Armed.Value, fromId, toId))
                    Launch(Armed.Value, fromId, toId);
                else
                    ShowToast(state.Territories[fromId].Hp <= PlayerProfile.CostOf(Armed.Value)
                        ? "Bu qal'ada askar yetarli emas"
                        : "Bu nishonga otib bo'lmaydi");
                return;
            }

            if (GameRules.SendableCount(config, state.Territories[fromId]) <= 0)
            {
                ShowToast("Qal'ada askar yetarli emas");
                return;
            }

            if (IsOnlineMatch)
            {
                SoldiersSent += GameRules.SendableCount(config, state.Territories[fromId]);
                SendCommand(CommandType.Send, fromId, toId);
                GameAudio.Play("send");
                return;
            }

            int before = state.Soldiers.Count;
            if (!simulation.SendSoldiers(humanPlayerId, fromId, toId))
            {
                ShowToast("Bu yo'nalishga yuborib bo'lmaydi");
                return;
            }

            GameAudio.Play("send");
            SoldiersSent += state.Soldiers.Count - before;

            // Profil: yangi chiqqan askarlarni tezlashtirish (botlarga ta'sir qilmaydi)
            float speed = PlayerProfile.SpeedMultiplier;
            for (int i = before; i < state.Soldiers.Count; i++)
            {
                SoldierInTransit soldier = state.Soldiers[i];
                soldier.TotalTicks = Mathf.Max(1, Mathf.RoundToInt(soldier.TotalTicks / speed));
                soldier.ElapsedTicks = Mathf.RoundToInt(soldier.ElapsedTicks / speed);
            }
        }

        private void ShowToast(string text)
        {
            toastText = L.T(text);
            toastUntil = Time.unscaledTime + Mathf.Max(0.2f, toastSeconds);
        }

        // ------------------------------------------------------------ vaqtinchalik HUD va kirish

        private void OnGUI()
        {
            if (simulation == null)
            {
                return;
            }

            if (showHud && !externalHud)
            {
                bool restarted = DrawHud();
                if (restarted)
                {
                    return;
                }
            }

            if (dragController != null && !simulation.IsOver && !Paused && !WeaponDragging
                && !gesture && Input.touchCount < 2 && Time.frameCount != gestureEndFrame)
            {
                dragController.Handle(Event.current);
            }
        }

        /// <summary>HUD chizadi. Yangi o'yin boshlangan bo'lsa true qaytaradi.</summary>
        private bool DrawHud()
        {
            int fontSize = Mathf.Max(14, Mathf.RoundToInt(Screen.height * hudFontScale));
            EnsureStyles(fontSize);

            Rect safe = Screen.safeArea;
            float top = (Screen.height - safe.yMax) + fontSize * 0.5f;
            float pad = fontSize * 0.6f;
            float lineHeight = fontSize * 1.8f;

            int left = Mathf.CeilToInt(Mathf.Max(0f, simulation.SecondsLeft));
            GUI.Label(
                new Rect(0f, top, Screen.width, lineHeight),
                string.Format("{0:00}:{1:00}", left / 60, left % 60),
                centerStyle);

            // qal'aning joni = askar, shuning uchun jami askar = hamma qal'alaringiz jonlari yig'indisi
            int soldiers = GameRules.TotalHp(simulation.State, humanPlayerId);
            GUI.Label(
                new Rect(0f, top + lineHeight, Screen.width, lineHeight),
                "Askar: " + soldiers,
                centerStyle);

            GUI.Label(
                new Rect(pad, top, fontSize * 9f, lineHeight),
                "Level: " + level,
                centerStyle);

            if (GUI.Button(
                new Rect(pad, top + lineHeight, fontSize * 7.5f, fontSize * 2.2f),
                "Qaytadan",
                buttonStyle))
            {
                StartMatch();
                return true;
            }

            if (Time.unscaledTime < toastUntil)
            {
                GUI.Label(
                    new Rect(0f, Screen.height * 0.82f, Screen.width, lineHeight * 1.4f),
                    toastText,
                    toastStyle);
            }

            if (simulation.IsOver)
            {
                return DrawResult(fontSize);
            }

            return false;
        }

        private bool DrawResult(int fontSize)
        {
            int winner = simulation.WinnerId;
            string title;
            if (winner == GameRules.NoWinner)
            {
                title = "Durang";
            }
            else if (winner == humanPlayerId)
            {
                title = "G'alaba!";
            }
            else
            {
                title = "Mag'lubiyat";
            }

            float width = Mathf.Min(Screen.width * 0.8f, fontSize * 16f);
            float height = fontSize * 8f;
            Rect box = new Rect((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height);
            GUI.Box(box, GUIContent.none);

            GUI.Label(
                new Rect(box.x, box.y + fontSize * 0.8f, box.width, fontSize * 3f),
                title,
                bigStyle);

            Rect button = new Rect(
                box.x + (box.width - fontSize * 10f) * 0.5f,
                box.y + fontSize * 4.6f,
                fontSize * 10f,
                fontSize * 2.4f);

            if (GUI.Button(button, "Qayta o'ynash", buttonStyle))
            {
                StartMatch();
                return true;
            }

            return false;
        }

        private void EnsureStyles(int fontSize)
        {
            if (centerStyle != null && styleFontSize == fontSize)
            {
                return;
            }

            centerStyle = new GUIStyle(GUI.skin.label);
            centerStyle.fontSize = fontSize;
            centerStyle.alignment = TextAnchor.MiddleCenter;
            centerStyle.normal.textColor = Color.white;

            bigStyle = new GUIStyle(GUI.skin.label);
            bigStyle.fontSize = Mathf.RoundToInt(fontSize * 2f);
            bigStyle.alignment = TextAnchor.MiddleCenter;
            bigStyle.fontStyle = FontStyle.Bold;
            bigStyle.normal.textColor = Color.white;

            buttonStyle = new GUIStyle(GUI.skin.button);
            buttonStyle.fontSize = fontSize;

            toastStyle = new GUIStyle(GUI.skin.label);
            toastStyle.fontSize = fontSize;
            toastStyle.alignment = TextAnchor.MiddleCenter;
            toastStyle.fontStyle = FontStyle.Bold;
            toastStyle.normal.textColor = new Color(1f, 0.85f, 0.4f, 1f);

            styleFontSize = fontSize;
        }
    }
}