using Game.Core;
using Game.Core.Net;
using NUnit.Framework;

namespace Game.Tests
{
    /// <summary>2 va 4 kishilik o'yin: hamma bir-biriga dushman.</summary>
    public class FreeForAllTests
    {
        private static OnlineMatch Match(int players)
        {
            GameConfig config = OnlineSetup.Config();
            MapData map;
            GameState state = OnlineSetup.Build(config, 1234, 12, players, out map);
            return new OnlineMatch(config, state, new OnlineWeaponRules());
        }

        [Test]
        public void Build_FourPlayers_EachHasOwnCastle()
        {
            GameState state = Match(4).Simulation.State;
            Assert.AreEqual(4, state.Players.Count);
            for (int p = 0; p < 4; p++)
            {
                Assert.IsFalse(state.Players[p].IsBot);
                Assert.AreEqual(1, GameRules.CountTerritories(state, p));
            }
        }

        [Test]
        public void Arrival_AnyOtherPlayer_IsEnemy()
        {
            OnlineMatch match = Match(4);
            GameState state = match.Simulation.State;
            for (int attacker = 0; attacker < 4; attacker++)
                for (int owner = 0; owner < 4; owner++)
                {
                    if (attacker == owner) continue;
                    state.Territories[0].OwnerId = owner;
                    state.Territories[0].Hp = 5;
                    GameRules.ApplyArrival(state, OnlineSetup.Config(), attacker, 0);
                    Assert.AreEqual(4, state.Territories[0].Hp);
                }
        }

        [Test]
        public void Forfeit_OnePlayer_OthersContinue()
        {
            OnlineMatch match = Match(4);
            match.Forfeit(2);
            Assert.IsTrue(match.Simulation.State.Players[2].IsEliminated);
            Assert.AreEqual(0, GameRules.CountTerritories(match.Simulation.State, 2));
            Assert.IsFalse(match.Simulation.IsOver);
        }

        [Test]
        public void Forfeit_Duel_OtherWins()
        {
            OnlineMatch match = Match(2);
            match.Forfeit(0);
            Assert.IsTrue(match.Simulation.IsOver);
            Assert.AreEqual(1, match.Simulation.WinnerId);
        }

        [Test]
        public void Places_LaterEliminationIsHigher()
        {
            OnlineMatch match = Match(4);
            match.Forfeit(3);
            match.Tick(1f);
            match.Forfeit(1);
            int[] places = match.Places();
            Assert.AreEqual(3, places[3]);
            Assert.AreEqual(2, places[1]);
        }

        [Test]
        public void Strike_FromEliminatedPlayer_DoesNothing()
        {
            OnlineMatch match = Match(4);
            match.Forfeit(2);
            GameState state = match.Simulation.State;
            GameRules.ApplyStrike(state, OnlineSetup.Config(), 2, 0, 50);
            Assert.AreNotEqual(2, state.Territories[0].OwnerId);
        }

        [Test]
        public void Rating_WinnerAlwaysGainsAtLeastOne()
        {
            int[] change = Economy.RatingChanges(new[] { 2000, 800 }, new[] { 0, 1 });
            Assert.AreEqual(1, change[0]);
        }

        [Test]
        public void Matchmaker_PicksClosestRating()
        {
            int[] chosen = Matchmaker.Find(new[] { 1000, 1600, 1050 }, new double[] { 0, 0, 0 }, 2);
            CollectionAssert.AreEqual(new[] { 0, 2 }, chosen);
        }

        [Test]
        public void Matchmaker_FarRating_WaitsThenMatches()
        {
            var ratings = new[] { 1000, 1500 };
            Assert.IsNull(Matchmaker.Find(ratings, new double[] { 0, 0 }, 2));
            Assert.IsNotNull(Matchmaker.Find(ratings, new double[] { 20, 0 }, 2));
        }

        [Test]
        public void Matchmaker_Four_NeedsFourClosePlayers()
        {
            var waits = new double[] { 0, 0, 0, 0, 0 };
            Assert.IsNull(Matchmaker.Find(new[] { 1000, 1010, 1020 }, new double[] { 0, 0, 0 }, 4));
            int[] chosen = Matchmaker.Find(new[] { 1000, 2000, 1010, 1020, 990 }, waits, 4);
            CollectionAssert.DoesNotContain(chosen, 1);
        }

        [Test]
        public void Rating_Duel_MatchesElo()
        {
            int[] change = Economy.RatingChanges(new[] { 1000, 1000 }, new[] { 0, 1 });
            Assert.AreEqual(16, change[0]);
            Assert.AreEqual(-16, change[1]);
        }

        [Test]
        public void Rating_Four_WinnerGainsLoserLoses()
        {
            int[] change = Economy.RatingChanges(new[] { 1000, 1000, 1000, 1000 }, new[] { 0, 1, 2, 3 });
            Assert.Greater(change[0], change[1]);
            Assert.Greater(change[1], change[2]);
            Assert.Greater(change[2], change[3]);
            Assert.AreEqual(0, change[0] + change[1] + change[2] + change[3]);
        }
    }
}
