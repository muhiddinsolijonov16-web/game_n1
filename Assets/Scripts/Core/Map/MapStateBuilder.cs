using System;

namespace Game.Core
{
    /// <summary>
    /// Yaratilgan xaritani (MapData) o'yin holatiga (GameState) aylantiradi:
    /// har bir hudud uchun Territory, boshlang'ich hududlar o'yinchilarga, qolganlari neytral,
    /// qo'shnilik MapData dagi qo'shnilikdan olinadi. Unity'ga bog'liq emas.
    /// </summary>
    public static class MapStateBuilder
    {
        /// <summary>
        /// O'yin holatini quradi. O'yinchilar soni = boshlang'ich hududlar soni.
        /// humanPlayerId dagi o'yinchi odam, qolganlari bot.
        /// </summary>
        public static GameState Build(MapData map, GameConfig config, int humanPlayerId = 0)
        {
            if (map == null) throw new ArgumentNullException(nameof(map));
            if (config == null) throw new ArgumentNullException(nameof(config));

            var state = new GameState();

            int playerCount = map.StartRegionIds.Count;
            for (int p = 0; p < playerCount; p++)
            {
                state.Players.Add(new Player(p, p != humanPlayerId));
            }

            for (int i = 0; i < map.Regions.Count; i++)
            {
                MapRegion region = map.Regions[i];
                if (region.Id != i)
                {
                    throw new InvalidOperationException(
                        "Hudud raqami ro'yxat indeksiga teng bo'lishi kerak: indeks " + i + ", raqam " + region.Id);
                }

                state.Territories.Add(new Territory(
                    i,
                    (float)region.Site.X,
                    (float)region.Site.Y,
                    Territory.Neutral,
                    config.NeutralHp));
            }

            for (int p = 0; p < playerCount; p++)
            {
                int startId = map.StartRegionIds[p];
                if (!state.IsValidTerritory(startId))
                {
                    throw new InvalidOperationException("Boshlang'ich hudud raqami noto'g'ri: " + startId);
                }

                Territory start = state.Territories[startId];
                start.OwnerId = p;
                start.Hp = config.StartHp;
            }

            for (int i = 0; i < map.Regions.Count; i++)
            {
                int[] neighbors = map.Regions[i].Neighbors;
                if (neighbors == null) continue;
                for (int n = 0; n < neighbors.Length; n++)
                {
                    state.Connect(i, neighbors[n]);
                }
            }

            return state;
        }
    }
}