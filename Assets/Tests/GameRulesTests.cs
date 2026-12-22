using Game.Core;
using NUnit.Framework;

/// <summary>Core qoidalari uchun EditMode testlar. Qal'aning joni = undagi askarlar soni.</summary>
public class GameRulesTests
{
    private GameConfig _config;
    private GameState _state;
    private GameSimulation _sim;

    /// <summary>Har testdan oldin 4 hududli xarita yaratadi.</summary>
    [SetUp]
    public void SetUp()
    {
        _config = new GameConfig();
        _state = CreateState(_config);
        _sim = new GameSimulation(_config, _state);
    }

    /// <summary>0: qizil, 1: ko'k, 2 va 3: neytral.</summary>
    private static GameState CreateState(GameConfig config)
    {
        var state = new GameState();
        state.Players.Add(new Player(0, false));
        state.Players.Add(new Player(1, true));
        state.Territories.Add(new Territory(0, 0f, -3f, 0, config.StartHp));
        state.Territories.Add(new Territory(1, 0f, 3f, 1, config.StartHp));
        state.Territories.Add(new Territory(2, -2f, 0f, Territory.Neutral, config.NeutralHp));
        state.Territories.Add(new Territory(3, 2f, 0f, Territory.Neutral, config.NeutralHp));
        state.Connect(0, 2);
        state.Connect(0, 3);
        state.Connect(1, 2);
        state.Connect(1, 3);
        state.Connect(2, 3);
        return state;
    }

    /// <summary>Berilgan sondagi qadamni bajaradi.</summary>
    private void Run(int ticks)
    {
        for (int i = 0; i < ticks; i++) _sim.Step();
    }

    /// <summary>Qal'a joni belgilangan vaqtda +1 bo'ladi.</summary>
    [Test]
    public void SoldierSpawnsOnInterval()
    {
        Run(39);
        Assert.AreEqual(_config.StartHp, _state.Territories[0].Hp);
        Run(1);
        Assert.AreEqual(_config.StartHp + 1, _state.Territories[0].Hp);
    }

    /// <summary>Yuborish qal'a jonini kamaytiradi, nishon joni askar yetib borganda o'zgaradi.</summary>
    [Test]
    public void AttackTakesOneHpOnArrival()
    {
        _state.Territories[0].Hp = 2;
        Assert.IsTrue(_sim.SendSoldiers(0, 0, 2));
        Assert.AreEqual(1, _state.Territories[0].Hp);
        Run(29);
        Assert.AreEqual(2, _state.Territories[2].Hp);
        Run(1);
        Assert.AreEqual(1, _state.Territories[2].Hp);
        Assert.AreEqual(0, _state.Soldiers.Count);
    }

    /// <summary>Jon 0 bo'lsa hudud egallanadi.</summary>
    [Test]
    public void TerritoryIsCapturedAtZeroHp()
    {
        _state.Territories[0].Hp = 3;
        Assert.IsTrue(_sim.SendSoldiers(0, 0, 2));
        Run(30);
        Assert.AreEqual(0, _state.Territories[2].OwnerId);
        Assert.AreEqual(_config.CapturedHp, _state.Territories[2].Hp);
    }

    /// <summary>O'z hududiga kelgan askar jonni oshiradi, chegaragacha.</summary>
    [Test]
    public void ReinforcementStopsAtMaxHp()
    {
        _state.Territories[2].OwnerId = 0;
        _state.Territories[2].Hp = _config.MaxHp - 1;
        _state.Territories[0].Hp = 3;
        Assert.IsTrue(_sim.SendSoldiers(0, 0, 2));
        Run(30);
        Assert.AreEqual(_config.MaxHp, _state.Territories[2].Hp);
    }

    /// <summary>Noto'g'ri buyruqlar rad etiladi.</summary>
    [Test]
    public void InvalidCommandsAreRejected()
    {
        _state.Territories[0].Hp = 1;
        Assert.IsFalse(_sim.SendSoldiers(0, 0, 2), "askar yo'q");
        _state.Territories[0].Hp = 3;
        Assert.IsFalse(_sim.SendSoldiers(0, 0, 1), "qo'shni emas");
        Assert.IsFalse(_sim.SendSoldiers(0, 1, 2), "boshqaning hududi");
        Assert.IsFalse(_sim.SendSoldiers(5, 0, 2), "o'yinchi yo'q");
        Assert.IsFalse(_sim.SendSoldiers(0, 0, 9), "hudud yo'q");
        Assert.AreEqual(3, _state.Territories[0].Hp);
    }

    /// <summary>Hududsiz qolgan o'yinchi chiqadi va o'yin tugaydi.</summary>
    [Test]
    public void LosingAllTerritoriesEndsMatch()
    {
        _state.Territories[2].OwnerId = 0;
        _state.Territories[1].Hp = 1;
        Assert.IsTrue(_sim.SendSoldiers(0, 2, 1));
        Run(30);
        Assert.IsTrue(_state.Players[1].IsEliminated);
        Assert.IsTrue(_sim.IsOver);
        Assert.AreEqual(0, _sim.WinnerId);
    }

    /// <summary>Teng holatda g'olib yo'q.</summary>
    [Test]
    public void EqualPlayersEndInDraw()
    {
        Run(3600);
        Assert.IsTrue(_sim.IsOver);
        Assert.AreEqual(GameRules.NoWinner, _sim.WinnerId);
    }

    /// <summary>To'liq o'yin: qizil ikki hududni oladi va 3 daqiqadan keyin yutadi.</summary>
    [Test]
    public void FullMatchFromStartToEnd()
    {
        while (!_sim.IsOver)
        {
            if (_state.Territories[2].OwnerId != 0) _sim.SendSoldiers(0, 0, 2);
            else if (_state.Territories[3].OwnerId != 0) _sim.SendSoldiers(0, 0, 3);
            _sim.Step();
        }

        Assert.AreEqual(3600, _state.Tick);
        Assert.AreEqual(3, GameRules.CountTerritories(_state, 0));
        Assert.AreEqual(75, GameRules.ControlPercent(_state, 0));
        Assert.AreEqual(0, _sim.WinnerId);
        Assert.IsFalse(_sim.SendSoldiers(0, 0, 2), "o'yin tugagan");
    }
}