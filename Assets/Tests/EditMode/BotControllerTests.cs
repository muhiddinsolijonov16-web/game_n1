using NUnit.Framework;

namespace Game.Core.Tests
{
    [TestFixture]
    public class BotControllerTests
    {
        private GameConfig _config;
        private GameState _state;
        private GameSimulation _simulation;
        private BotController _bot;

        /// <summary>Qator: 0 (odam) - 1 (neytral) - 2 (bot) - 3 (neytral).</summary>
        [SetUp]
        public void SetUp()
        {
            _config = new GameConfig();
            _state = new GameState();
            _state.Players.Add(new Player(0, false));
            _state.Players.Add(new Player(1, true));
            _state.Territories.Add(new Territory(0, 0f, 0f, 0, 3));
            _state.Territories.Add(new Territory(1, 3f, 0f, Territory.Neutral, 2));
            _state.Territories.Add(new Territory(2, 6f, 0f, 1, 3));
            _state.Territories.Add(new Territory(3, 9f, 0f, Territory.Neutral, 5));
            _state.Connect(0, 1);
            _state.Connect(1, 2);
            _state.Connect(2, 3);
            _simulation = new GameSimulation(_config, _state);
            _bot = new BotController(_simulation, _config);
        }

        /// <summary>Bot egallay oladigan eng zaif qo'shniga hujum qiladi.</summary>
        [Test]
        public void Act_AttacksCapturableNeighbor()
        {
            Assert.IsTrue(_bot.Act(1));
            Assert.AreEqual(2, _state.Soldiers.Count);
            Assert.AreEqual(1, _state.Soldiers[0].ToId);
        }

        /// <summary>Kuchi yetmasa, bot kutadi.</summary>
        [Test]
        public void Act_WaitsWhenTooWeak()
        {
            _state.Territories[2].Hp = 2;
            Assert.IsFalse(_bot.Act(1));
            Assert.AreEqual(0, _state.Soldiers.Count);
        }

        /// <summary>Qal'a to'lib qolsa, egallay olmasa ham hujum qiladi.</summary>
        [Test]
        public void Act_PressuresWhenFull()
        {
            _state.Territories[2].Hp = _config.MaxHp;
            _state.Territories[1].OwnerId = 0;
            _state.Territories[1].Hp = _config.MaxHp;
            _state.Territories[3].Hp = _config.MaxHp;
            Assert.IsTrue(_bot.Act(1));
            Assert.Greater(_state.Soldiers.Count, 0);
        }

        /// <summary>O'ylash vaqti kelmaguncha bot buyruq bermaydi.</summary>
        [Test]
        public void Update_ActsOnlyAfterThinkInterval()
        {
            for (int i = 0; i < 39; i++)
            {
                _simulation.Step();
                _bot.Update();
            }
            Assert.AreEqual(0, _state.Soldiers.Count);

            _simulation.Step();
            _bot.Update();
            Assert.Greater(_state.Soldiers.Count, 0);
        }

        /// <summary>Bot hech narsa qilmayotgan odamni 3 daqiqada yengadi.</summary>
        [Test]
        public void Bot_BeatsIdlePlayer()
        {
            while (!_simulation.IsOver)
            {
                _simulation.Step();
                _bot.Update();
            }
            Assert.AreEqual(1, _simulation.WinnerId);
        }
    }
}