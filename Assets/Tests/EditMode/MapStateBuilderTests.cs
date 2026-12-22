using NUnit.Framework;

namespace Game.Core.Tests
{
    [TestFixture]
    public class MapStateBuilderTests
    {
        private static readonly int[] Seeds = { 1, 7, 42, 1234, 99999 };

        /// <summary>Hududlar soni xaritadagi hududlar soniga teng.</summary>
        [Test]
        public void Build_TerritoryCountMatchesRegions()
        {
            foreach (int seed in Seeds)
            {
                MapData map = MapGenerator.Generate(seed);
                GameState state = MapStateBuilder.Build(map, new GameConfig());

                Assert.AreEqual(map.Regions.Count, state.Territories.Count, "seed " + seed);
                for (int i = 0; i < state.Territories.Count; i++)
                {
                    Assert.AreEqual(i, state.Territories[i].Id, "seed " + seed);
                }
            }
        }

        /// <summary>Boshlang'ich hududlar o'yinchilarga beriladi va boshlang'ich jonga ega.</summary>
        [Test]
        public void Build_StartRegionsOwnedByEachPlayerWithStartHp()
        {
            var config = new GameConfig { StartHp = 4 };
            foreach (int seed in Seeds)
            {
                MapData map = MapGenerator.Generate(seed);
                GameState state = MapStateBuilder.Build(map, config);

                Assert.AreEqual(map.StartRegionIds.Count, state.Players.Count, "seed " + seed);
                for (int p = 0; p < state.Players.Count; p++)
                {
                    Territory start = state.Territories[map.StartRegionIds[p]];
                    Assert.AreEqual(p, start.OwnerId, "seed " + seed);
                    Assert.AreEqual(4, start.Hp, "seed " + seed);
                }
            }
        }

        /// <summary>Qolgan hududlar neytral va neytral jonga ega.</summary>
        [Test]
        public void Build_OtherRegionsNeutralWithNeutralHp()
        {
            var config = new GameConfig { NeutralHp = 3 };
            foreach (int seed in Seeds)
            {
                MapData map = MapGenerator.Generate(seed);
                GameState state = MapStateBuilder.Build(map, config);

                int owned = 0;
                foreach (Territory territory in state.Territories)
                {
                    if (territory.OwnerId == Territory.Neutral)
                    {
                        Assert.AreEqual(3, territory.Hp, "seed " + seed);
                    }
                    else
                    {
                        owned++;
                    }
                }

                Assert.AreEqual(state.Players.Count, owned, "seed " + seed);
            }
        }

        /// <summary>Qo'shnilik ikki tomonlama va xaritadagi qo'shnilikka mos.</summary>
        [Test]
        public void Build_NeighborsAreSymmetricAndMatchMap()
        {
            foreach (int seed in Seeds)
            {
                MapData map = MapGenerator.Generate(seed);
                GameState state = MapStateBuilder.Build(map, new GameConfig());

                foreach (Territory territory in state.Territories)
                {
                    Assert.IsNotEmpty(territory.Neighbors, "seed " + seed + " hudud " + territory.Id);
                    foreach (int neighborId in territory.Neighbors)
                    {
                        Assert.IsTrue(state.Territories[neighborId].IsNeighbor(territory.Id), "seed " + seed);
                        Assert.IsTrue(map.AreAdjacent(territory.Id, neighborId), "seed " + seed);
                    }

                    foreach (int mapNeighbor in map.Regions[territory.Id].Neighbors)
                    {
                        Assert.IsTrue(territory.IsNeighbor(mapNeighbor), "seed " + seed);
                    }
                }
            }
        }

        /// <summary>Birinchi o'yinchi odam, qolganlari bot.</summary>
        [Test]
        public void Build_HumanPlayerIsNotBot()
        {
            MapData map = MapGenerator.Generate(42);
            GameState state = MapStateBuilder.Build(map, new GameConfig(), 0);

            Assert.IsFalse(state.Players[0].IsBot);
            for (int p = 1; p < state.Players.Count; p++)
            {
                Assert.IsTrue(state.Players[p].IsBot);
            }
        }

        /// <summary>Qurilgan holatda simulyatsiya ishlaydi: askar yuborilsa, neytral hudud joni kamayadi.</summary>
        [Test]
        public void Build_SimulationRunsAndSoldierHitsNeutralNeighbor()
        {
            var config = new GameConfig();
            MapData map = MapGenerator.Generate(42);
            GameState state = MapStateBuilder.Build(map, config);
            var simulation = new GameSimulation(config, state);

            // qal'a joni (= askar) vaqt o'tishi bilan o'sishini kutamiz
            int fromId = map.StartRegionIds[0];
            for (int i = 0; i < 200 && state.Territories[fromId].Hp <= config.StartHp; i++)
            {
                simulation.Step();
            }

            Assert.Greater(state.Territories[fromId].Hp, config.StartHp);

            // qal'ada 2 jon qoldiramiz: 1 tasi qoladi, aynan 1 ta askar chiqadi
            state.Territories[fromId].Hp = 2;

            int targetId = -1;
            foreach (int neighborId in state.Territories[fromId].Neighbors)
            {
                if (state.Territories[neighborId].OwnerId == Territory.Neutral)
                {
                    targetId = neighborId;
                    break;
                }
            }

            Assert.GreaterOrEqual(targetId, 0, "Neytral qo'shni topilmadi");
            Assert.IsTrue(simulation.SendSoldiers(0, fromId, targetId));
            Assert.AreEqual(1, state.Soldiers.Count);

            for (int i = 0; i < 100 && state.Soldiers.Count > 0; i++)
            {
                simulation.Step();
            }

            Assert.AreEqual(0, state.Soldiers.Count);
            Assert.AreEqual(config.NeutralHp - 1, state.Territories[targetId].Hp);
        }

        /// <summary>Bo'sh argumentlar xato beradi.</summary>
        [Test]
        public void Build_NullArguments_Throw()
        {
            Assert.Throws<System.ArgumentNullException>(() => MapStateBuilder.Build(null, new GameConfig()));
            Assert.Throws<System.ArgumentNullException>(() => MapStateBuilder.Build(MapGenerator.Generate(1), null));
        }

        /// <summary>TickFraction har doim 0 va 1 orasida.</summary>
        [Test]
        public void Simulation_TickFractionStaysInRange()
        {
            var config = new GameConfig();
            MapData map = MapGenerator.Generate(5);
            var simulation = new GameSimulation(config, MapStateBuilder.Build(map, config));

            for (int i = 0; i < 50; i++)
            {
                simulation.Tick(0.013f);
                Assert.GreaterOrEqual(simulation.TickFraction, 0f);
                Assert.LessOrEqual(simulation.TickFraction, 1f);
            }
        }
    }
}