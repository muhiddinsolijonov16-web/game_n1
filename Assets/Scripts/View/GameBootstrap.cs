using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.View
{
    /// <summary>Prototip: holatni yaratadi, simulyatsiyani yuritadi va chizadi.</summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        [SerializeField] private float spawnInterval = 2f;
        [SerializeField] private int maxVisibleSoldiers = 30;
        [SerializeField] private int soldiersPerRow = 10;
        [SerializeField] private float soldierSpacing = 0.35f;
        [SerializeField] private float rowSpacing = 0.5f;
        [SerializeField] private Color[] playerColors =
        {
            new Color(0.93f, 0.26f, 0.27f),
            new Color(0.23f, 0.51f, 0.96f)
        };
        [SerializeField] private Color neutralColor = new Color(0.55f, 0.58f, 0.65f);

        private GameSimulation _simulation;
        private Sprite _circle;
        private Sprite _square;
        private readonly List<int> _shown = new List<int>();

        /// <summary>O'yinni boshlang'ich holatga keltiradi.</summary>
        private void Start()
        {
            _circle = SpriteFactory.Circle();
            _square = SpriteFactory.Square();

            var config = new GameConfig { SpawnIntervalSeconds = spawnInterval };
            GameState state = CreateState(config);
            _simulation = new GameSimulation(config, state);

            foreach (Territory territory in state.Territories) DrawCastle(territory);
            foreach (Player unused in state.Players) _shown.Add(0);
        }

        /// <summary>Har kadrda simulyatsiya va ko'rinishni yangilaydi.</summary>
        private void Update()
        {
            if (_simulation == null) return;
            _simulation.Tick(Time.deltaTime);

            foreach (Player player in _simulation.State.Players)
            {
                int target = Mathf.Min(player.Soldiers, maxVisibleSoldiers);
                while (_shown[player.Id] < target)
                {
                    DrawSoldier(player.Id, _shown[player.Id]);
                    _shown[player.Id]++;
                }
            }
        }

        /// <summary>Sinov uchun 4 hududli kichik xarita.</summary>
        private static GameState CreateState(GameConfig config)
        {
            var state = new GameState();
            state.Players.Add(new Player(0, false));
            state.Players.Add(new Player(1, true));

            state.Territories.Add(new Territory(0, 0f, -3.5f, 0, config.StartHp));
            state.Territories.Add(new Territory(1, 0f, 3.5f, 1, config.StartHp));
            state.Territories.Add(new Territory(2, -2.2f, 0f, Territory.Neutral, config.NeutralHp));
            state.Territories.Add(new Territory(3, 2.2f, 0f, Territory.Neutral, config.NeutralHp));

            state.Connect(0, 2);
            state.Connect(0, 3);
            state.Connect(1, 2);
            state.Connect(1, 3);
            state.Connect(2, 3);
            return state;
        }

        /// <summary>O'yinchi rangini qaytaradi.</summary>
        private Color ColorOf(int ownerId)
        {
            bool valid = playerColors != null && ownerId >= 0 && ownerId < playerColors.Length;
            return valid ? playerColors[ownerId] : neutralColor;
        }

        /// <summary>Qal'ani uchta kvadratdan yasaydi.</summary>
        private void DrawCastle(Territory territory)
        {
            var center = new Vector2(territory.X, territory.Y);
            Color color = ColorOf(territory.OwnerId);
            CreatePart("Castle " + territory.Id, _square, center, new Vector2(1.2f, 0.8f), color);
            CreatePart("Tower L", _square, center + new Vector2(-0.45f, 0.55f), new Vector2(0.3f, 0.35f), color);
            CreatePart("Tower R", _square, center + new Vector2(0.45f, 0.55f), new Vector2(0.3f, 0.35f), color);
        }

        /// <summary>Tana va boshdan iborat bitta odamcha chizadi.</summary>
        private void DrawSoldier(int playerId, int index)
        {
            Territory home = _simulation.State.Territories[playerId];
            int perRow = Mathf.Max(1, soldiersPerRow);
            float direction = home.Y < 0f ? -1f : 1f;
            float x = home.X + (index % perRow - (perRow - 1) / 2f) * soldierSpacing;
            float y = home.Y + direction * (1.1f + index / perRow * rowSpacing);
            var position = new Vector2(x, y);
            Color color = ColorOf(playerId);

            CreatePart("Soldier body", _circle, position, new Vector2(0.24f, 0.3f), color);
            CreatePart("Soldier head", _circle, position + new Vector2(0f, 0.2f), new Vector2(0.18f, 0.18f), color);
        }

        /// <summary>Sahnaga bitta rangli shakl qo'shadi.</summary>
        private void CreatePart(string partName, Sprite sprite, Vector2 position, Vector2 size, Color color)
        {
            var part = new GameObject(partName);
            part.transform.SetParent(transform);
            part.transform.position = position;
            part.transform.localScale = new Vector3(size.x, size.y, 1f);
            var spriteRenderer = part.AddComponent<SpriteRenderer>();
            spriteRenderer.sprite = sprite;
            spriteRenderer.color = color;
        }

        /// <summary>Vaqt va askarlar sonini ekranga yozadi.</summary>
        private void OnGUI()
        {
            if (_simulation == null) return;

            float scale = Screen.width / 540f;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float top = (Screen.height - Screen.safeArea.yMax) / scale + 10f;
            var style = new GUIStyle(GUI.skin.label) { fontSize = 24, alignment = TextAnchor.MiddleCenter };

            int left = Mathf.CeilToInt(_simulation.SecondsLeft);
            GUI.Label(new Rect(0, top, 540, 34), $"{left / 60:00}:{left % 60:00}", style);

            List<Player> players = _simulation.State.Players;
            GUI.Label(new Rect(0, top + 34, 540, 34),
                $"Siz: {players[0].Soldiers} askar    Bot: {players[1].Soldiers} askar", style);
        }
    }
}
