using NUnit.Framework;

namespace Game.Core.Tests
{
    [TestFixture]
    public class SendFormationTests
    {
        /// <summary>0 (o'yinchi) - 1 (neytral) - 2 (bot) qatordagi uchta hudud.</summary>
        private static GameState CreateState(GameConfig config)
        {
            var state = new GameState();
            state.Players.Add(new Player(0, false));
            state.Players.Add(new Player(1, true));

            state.Territories.Add(new Territory(0, 0f, 0f, 0, config.StartHp));
            state.Territories.Add(new Territory(1, 3f, 0f, Territory.Neutral, config.NeutralHp));
            state.Territories.Add(new Territory(2, 6f, 0f, 1, config.StartHp));

            state.Connect(0, 1);
            state.Connect(1, 2);
            return state;
        }

        /// <summary>Yuborilganda qal'ada KeepHp qoladi, qolgan jon alohida askar bo'lib chiqadi.</summary>
        [Test]
        public void Send_TakesEverythingExceptKeepHp()
        {
            var config = new GameConfig { KeepHp = 1 };
            GameState state = CreateState(config);
            state.Territories[0].Hp = 6;
            var simulation = new GameSimulation(config, state);

            Assert.IsTrue(simulation.SendSoldiers(0, 0, 1));

            Assert.AreEqual(5, state.Soldiers.Count);
            Assert.AreEqual(1, state.Territories[0].Hp);
        }

        /// <summary>KeepHp 2 bo'lsa, qal'ada 2 ta jon qoladi.</summary>
        [Test]
        public void Send_RespectsCustomKeepHp()
        {
            var config = new GameConfig { KeepHp = 2 };
            GameState state = CreateState(config);
            state.Territories[0].Hp = 6;
            var simulation = new GameSimulation(config, state);

            Assert.IsTrue(simulation.SendSoldiers(0, 0, 1));

            Assert.AreEqual(4, state.Soldiers.Count);
            Assert.AreEqual(2, state.Territories[0].Hp);
        }

        /// <summary>Qal'ada faqat 1 jon bo'lsa, yuborib bo'lmaydi.</summary>
        [Test]
        public void Send_FailsWhenOnlyKeepHpLeft()
        {
            var config = new GameConfig();
            GameState state = CreateState(config);
            state.Territories[0].Hp = 1;
            var simulation = new GameSimulation(config, state);

            Assert.IsFalse(simulation.SendSoldiers(0, 0, 1));

            Assert.AreEqual(0, state.Soldiers.Count);
            Assert.AreEqual(1, state.Territories[0].Hp);
        }

        /// <summary>Egasi emas, qo'shni emas yoki noto'g'ri raqam bo'lsa, yuborib bo'lmaydi.</summary>
        [Test]
        public void Send_FailsForNotOwnedNotNeighborOrInvalid()
        {
            var config = new GameConfig();
            GameState state = CreateState(config);
            state.Territories[0].Hp = 6;
            state.Territories[1].Hp = 6;
            var simulation = new GameSimulation(config, state);

            Assert.IsFalse(simulation.SendSoldiers(0, 1, 2)); // 1-hudud neytral
            Assert.IsFalse(simulation.SendSoldiers(0, 0, 2)); // qo'shni emas
            Assert.IsFalse(simulation.SendSoldiers(0, 0, 99));
            Assert.IsFalse(simulation.SendSoldiers(9, 0, 1));
            Assert.AreEqual(0, state.Soldiers.Count);
            Assert.AreEqual(6, state.Territories[0].Hp);
        }

        /// <summary>Tezlik berilsa: askarlar ketma-ket chiqadi va birin-ketin yetib boradi.</summary>
        [Test]
        public void WithSpeed_SoldiersStartStaggeredAndArriveOneByOne()
        {
            var config = new GameConfig { SoldierSpeed = 3f, SendGapDistance = 1f };
            GameState state = CreateState(config);
            state.Territories[0].Hp = 4; // 3 ta askar chiqadi, 1 ta qoladi
            var simulation = new GameSimulation(config, state);

            Assert.IsTrue(simulation.SendSoldiers(0, 0, 1));
            Assert.AreEqual(3, state.Soldiers.Count);

            // masofa 3 birlik, tezlik 3 => 1 soniya = 20 qadam; oraliq 1/3 soniya = 7 qadam (6.67 yaxlitlanadi)
            const int travel = 20;
            const int gap = 7;
            for (int i = 0; i < 3; i++)
            {
                Assert.AreEqual(travel, state.Soldiers[i].TotalTicks);
                Assert.AreEqual(-i * gap, state.Soldiers[i].ElapsedTicks);
            }

            for (int i = 0; i < travel; i++) simulation.Step();
            Assert.AreEqual(Territory.Neutral, state.Territories[1].OwnerId);
            Assert.AreEqual(config.NeutralHp - 1, state.Territories[1].Hp);
            Assert.AreEqual(2, state.Soldiers.Count);

            for (int i = 0; i < gap; i++) simulation.Step();
            Assert.AreEqual(0, state.Territories[1].OwnerId);
            Assert.AreEqual(config.CapturedHp, state.Territories[1].Hp);
            Assert.AreEqual(1, state.Soldiers.Count);

            for (int i = 0; i < gap; i++) simulation.Step();
            Assert.AreEqual(config.CapturedHp + 1, state.Territories[1].Hp);
            Assert.AreEqual(0, state.Soldiers.Count);
        }

        /// <summary>Tezlik berilmasa: yo'l vaqti TravelSeconds, hamma askar bir vaqtda.</summary>
        [Test]
        public void WithoutSpeed_UsesTravelSecondsAndNoStagger()
        {
            var config = new GameConfig { TravelSeconds = 1.5f };
            GameState state = CreateState(config);
            state.Territories[0].Hp = 4;
            var simulation = new GameSimulation(config, state);

            Assert.IsTrue(simulation.SendSoldiers(0, 0, 1));

            Assert.AreEqual(3, state.Soldiers.Count);
            foreach (SoldierInTransit soldier in state.Soldiers)
            {
                Assert.AreEqual(30, soldier.TotalTicks);
                Assert.AreEqual(0, soldier.ElapsedTicks);
            }
        }

        /// <summary>Har o'yinchi qal'asi SpawnIntervalSeconds da +1 jon oladi, neytral qal'a olmaydi.</summary>
        [Test]
        public void Spawn_AddsOneHpPerInterval_OnlyForOwnedCastles()
        {
            var config = new GameConfig { SpawnIntervalSeconds = 2f }; // 40 qadam
            GameState state = CreateState(config);
            var simulation = new GameSimulation(config, state);

            for (int i = 0; i < 39; i++) simulation.Step();
            Assert.AreEqual(config.StartHp, state.Territories[0].Hp);

            simulation.Step();
            Assert.AreEqual(config.StartHp + 1, state.Territories[0].Hp);
            Assert.AreEqual(config.StartHp + 1, state.Territories[2].Hp);
            Assert.AreEqual(config.NeutralHp, state.Territories[1].Hp);
        }

        /// <summary>Har qal'a o'zi askar chiqaradi: ikki qal'ali o'yinchi ikki barobar tez o'sadi.</summary>
        [Test]
        public void Spawn_EachOwnedCastleSpawnsSeparately()
        {
            var config = new GameConfig { SpawnIntervalSeconds = 2f };
            GameState state = CreateState(config);
            state.Territories[1].OwnerId = 0;
            state.Territories[1].Hp = 3;
            var simulation = new GameSimulation(config, state);

            for (int i = 0; i < 40; i++) simulation.Step();

            Assert.AreEqual(4, state.Territories[0].Hp);
            Assert.AreEqual(4, state.Territories[1].Hp);
            Assert.AreEqual(8, GameRules.TotalHp(state, 0));
        }

        /// <summary>Jon MaxHp ga yetgach, yangi askar chiqmaydi.</summary>
        [Test]
        public void Spawn_StopsAtMaxHp()
        {
            var config = new GameConfig { SpawnIntervalSeconds = 2f, MaxHp = 5 };
            GameState state = CreateState(config);
            state.Territories[0].Hp = 5;
            var simulation = new GameSimulation(config, state);

            for (int i = 0; i < 80; i++) simulation.Step();

            Assert.AreEqual(5, state.Territories[0].Hp);
        }

        /// <summary>Do'st qal'aga yetgan askar +1 jon beradi.</summary>
        [Test]
        public void FriendlyArrival_AddsHp()
        {
            var config = new GameConfig { SoldierSpeed = 3f };
            GameState state = CreateState(config);
            state.Territories[1].OwnerId = 0;
            state.Territories[1].Hp = 2;
            state.Territories[0].Hp = 3; // 2 ta askar chiqadi
            var simulation = new GameSimulation(config, state);

            Assert.IsTrue(simulation.SendSoldiers(0, 0, 1));
            for (int i = 0; i < 20; i++) simulation.Step();

            Assert.AreEqual(4, state.Territories[1].Hp);
            Assert.AreEqual(1, state.Territories[0].Hp);
        }
    }
}