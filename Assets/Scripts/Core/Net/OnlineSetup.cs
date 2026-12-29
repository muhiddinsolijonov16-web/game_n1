namespace Game.Core.Net
{
    /// <summary>
    /// Online o'yin sozlamalari. Server va telefon aynan shu yerdan oladi,
    /// shuning uchun ikki tomonda xarita hech qachon farq qilmaydi.
    /// Hamma o'yinchi bir-biriga dushman (jamoa yo'q).
    /// </summary>
    public static class OnlineSetup
    {
        public const int Duel = 2;
        public const int Four = 4;

        public static bool IsValidPlayerCount(int count) => count == Duel || count == Four;

        public static GameConfig Config() => new GameConfig { SoldierSpeed = 1.2f, SendGapDistance = 1.02f };

        /// <summary>Xarita va boshlang'ich holat. Hamma o'yinchi odam.</summary>
        public static GameState Build(GameConfig config, int seed, int territories, int players, out MapData map)
        {
            map = MapGenerator.Generate(seed, new MapGenConfig { ForcedTerritoryCount = territories, PlayerCount = players });
            GameState state = MapStateBuilder.Build(map, config);
            for (int i = 0; i < state.Players.Count; i++) state.Players[i] = new Player(i, false);
            return state;
        }
    }
}
