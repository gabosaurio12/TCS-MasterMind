using MasterMind_Server.Contracts;
using MasterMind_Server.Services.MatchHelpers;
using NUnit.Framework;
using System;
using System.Collections.Generic;

namespace MasterMind_Server.Tests
{
    [TestFixture]
    public class MatchStateTests
    {
        private const string PlayerOne = "alpha";
        private const string PlayerTwo = "bravo";
        private const string Outsider = "charlie";
        private const int FirstRound = 1;
        private const int SecondRound = 2;
        private const int NoPoints = 0;
        private const int OnePoint = 1;
        private const int NegativePoints = -1;
        private const int RestoredRound = 4;
        private const int RestoredPoints = 1;
        private const int NoTries = 0;
        private const int FewerTries = 3;
        private const int MoreTries = 5;
        private const int FasterSeconds = 5;
        private const int SlowerSeconds = 7;

        private MatchState state;

        [SetUp]
        public void SetUp()
        {
            state = new MatchState();
        }

        [Test]
        public void TestDefaultRoundNumberIsFirstRound()
        {
            Assert.That(state.RoundNumber, Is.EqualTo(FirstRound));
        }

        [Test]
        public void TestApplyWinnerAwardsOnePoint()
        {
            state.Apply(WinRound(PlayerOne, FewerTries));

            Assert.That(state.GetPoints(PlayerOne), Is.EqualTo(OnePoint));
        }

        [Test]
        public void TestApplyWinnerAdvancesRoundNumber()
        {
            state.Apply(WinRound(PlayerOne, FewerTries));

            Assert.That(state.RoundNumber, Is.EqualTo(SecondRound));
        }

        [Test]
        public void TestApplyResultReportsRoundBeingPlayed()
        {
            var result = WinRound(PlayerOne, FewerTries);

            state.Apply(result);

            Assert.That(result.RoundNumber, Is.EqualTo(FirstRound));
        }

        [Test]
        public void TestApplyScoresReportWinnerPoints()
        {
            var result = WinRound(PlayerOne, FewerTries);

            state.Apply(result);

            Assert.That(result.Scores[0].Points, Is.EqualTo(OnePoint));
        }

        [Test]
        public void TestApplyFirstWinKeepsMatchOpen()
        {
            var result = WinRound(PlayerOne, FewerTries);

            state.Apply(result);

            Assert.That(result.IsMatchOver, Is.False);
        }

        [Test]
        public void TestApplySecondWinEndsMatch()
        {
            state.Apply(WinRound(PlayerOne, FewerTries));
            var result = WinRound(PlayerOne, FewerTries);

            state.Apply(result);

            Assert.That(result.IsMatchOver, Is.True);
        }

        [Test]
        public void TestApplyThirdWinKeepsMatchOver()
        {
            state.Apply(WinRound(PlayerOne, FewerTries));
            state.Apply(WinRound(PlayerOne, FewerTries));
            var result = WinRound(PlayerOne, FewerTries);

            state.Apply(result);

            Assert.That(result.IsMatchOver, Is.True);
        }

        [Test]
        public void TestApplyTieAwardsNoPoint()
        {
            state.Apply(TieRound());

            Assert.That(state.GetPoints(PlayerOne), Is.EqualTo(NoPoints));
        }

        [Test]
        public void TestApplyTieKeepsRoundNumber()
        {
            state.Apply(TieRound());

            Assert.That(state.RoundNumber, Is.EqualTo(FirstRound));
        }

        [Test]
        public void TestApplyEmptyWinnerAwardsNoPoint()
        {
            var result = TieRound();
            result.WinnerUsername = string.Empty;

            state.Apply(result);

            Assert.That(state.GetPoints(PlayerOne), Is.EqualTo(NoPoints));
        }

        [Test]
        public void TestApplyWinnerOutsidePlayersStillAwardsPoint()
        {
            state.Apply(WinRound(Outsider, FewerTries));

            Assert.That(state.GetPoints(Outsider), Is.EqualTo(OnePoint));
        }

        [Test]
        public void TestApplyWithoutPlayersReturnsEmptyScores()
        {
            var result = new RoundResult { Players = new OpponentProgress[0] };

            state.Apply(result);

            Assert.That(result.Scores, Is.Empty);
        }

        [Test]
        public void TestApplyWinnerCaseInsensitivePoints()
        {
            state.Apply(WinRound(PlayerOne.ToUpperInvariant(), FewerTries));

            Assert.That(state.GetPoints(PlayerOne), Is.EqualTo(OnePoint));
        }

        [Test]
        public void TestApplyReturnsBestTriesOfWinner()
        {
            var bestTries = state.Apply(WinRound(PlayerOne, FewerTries));

            Assert.That(bestTries[PlayerOne], Is.EqualTo(FewerTries));
        }

        [Test]
        public void TestApplyBetterTriesReplacesBestTries()
        {
            state.Apply(WinRound(PlayerOne, MoreTries));

            var bestTries = state.Apply(WinRound(PlayerOne, FewerTries));

            Assert.That(bestTries[PlayerOne], Is.EqualTo(FewerTries));
        }

        [Test]
        public void TestApplyWorseTriesKeepsBestTries()
        {
            state.Apply(WinRound(PlayerOne, FewerTries));

            var bestTries = state.Apply(WinRound(PlayerOne, MoreTries));

            Assert.That(bestTries[PlayerOne], Is.EqualTo(FewerTries));
        }

        [Test]
        public void TestApplyReturnedTriesIsDetachedCopy()
        {
            var returned = state.Apply(WinRound(PlayerOne, FewerTries));
            ((IDictionary<string, int>)returned)[PlayerOne] = MoreTries;

            var next = state.Apply(TieRound());

            Assert.That(next[PlayerOne], Is.EqualTo(FewerTries));
        }

        [Test]
        public void TestApplyNullResultThrowsNullReference()
        {
            Assert.Throws<NullReferenceException>(() => state.Apply(null));
        }

        [Test]
        public void TestGetPointsNullUsernameReturnsZero()
        {
            Assert.That(state.GetPoints(null), Is.EqualTo(NoPoints));
        }

        [Test]
        public void TestGetPointsUnknownUsernameReturnsZero()
        {
            Assert.That(state.GetPoints(Outsider), Is.EqualTo(NoPoints));
        }

        [Test]
        public void TestRecordWinnerSecondsReplacesWithLowerValue()
        {
            state.RecordWinnerSeconds(PlayerOne, SlowerSeconds);
            state.RecordWinnerSeconds(PlayerOne, FasterSeconds);

            Assert.That(state.GetBestSeconds()[PlayerOne], Is.EqualTo(FasterSeconds));
        }

        [Test]
        public void TestRecordWinnerSecondsKeepsLowerWhenSlowerRecorded()
        {
            state.RecordWinnerSeconds(PlayerOne, FasterSeconds);
            state.RecordWinnerSeconds(PlayerOne, SlowerSeconds);

            Assert.That(state.GetBestSeconds()[PlayerOne], Is.EqualTo(FasterSeconds));
        }

        [Test]
        public void TestRecordWinnerSecondsSameValueKeepsValue()
        {
            state.RecordWinnerSeconds(PlayerOne, FasterSeconds);
            state.RecordWinnerSeconds(PlayerOne, FasterSeconds);

            Assert.That(state.GetBestSeconds()[PlayerOne], Is.EqualTo(FasterSeconds));
        }

        [Test]
        public void TestRecordWinnerSecondsCaseInsensitiveKeepsLowest()
        {
            state.RecordWinnerSeconds(PlayerOne.ToUpperInvariant(), SlowerSeconds);
            state.RecordWinnerSeconds(PlayerOne, FasterSeconds);

            Assert.That(state.GetBestSeconds()[PlayerOne], Is.EqualTo(FasterSeconds));
        }

        [Test]
        public void TestRecordWinnerSecondsNullUsernameThrowsArgumentNull()
        {
            Assert.Throws<ArgumentNullException>(() => state.RecordWinnerSeconds(null, FasterSeconds));
        }

        [Test]
        public void TestGetBestSecondsWithoutRecordsIsEmpty()
        {
            Assert.That(state.GetBestSeconds(), Is.Empty);
        }

        [Test]
        public void TestGetBestSecondsReturnsDetachedCopy()
        {
            state.RecordWinnerSeconds(PlayerOne, FasterSeconds);
            var copy = state.GetBestSeconds();
            ((IDictionary<string, int>)copy)[PlayerOne] = SlowerSeconds;

            Assert.That(state.GetBestSeconds()[PlayerOne], Is.EqualTo(FasterSeconds));
        }

        [Test]
        public void TestRestoreConstructorRestoresRoundNumber()
        {
            var restored = new MatchState(RestoredRound, PointsFor(PlayerOne, NoPoints));

            Assert.That(restored.RoundNumber, Is.EqualTo(RestoredRound));
        }

        [Test]
        public void TestRestoreConstructorRestoresPoints()
        {
            var restored = new MatchState(FirstRound, PointsFor(PlayerOne, RestoredPoints));

            Assert.That(restored.GetPoints(PlayerOne), Is.EqualTo(RestoredPoints));
        }

        [Test]
        public void TestRestoreConstructorRestoredPointsCountTowardMatchOver()
        {
            var restored = new MatchState(FirstRound, PointsFor(PlayerOne, RestoredPoints));

            var result = WinRound(PlayerOne, FewerTries);
            restored.Apply(result);

            Assert.That(result.IsMatchOver, Is.True);
        }

        [Test]
        public void TestRestoreConstructorNegativePointsAreKept()
        {
            var restored = new MatchState(FirstRound, PointsFor(PlayerOne, NegativePoints));

            Assert.That(restored.GetPoints(PlayerOne), Is.EqualTo(NegativePoints));
        }

        [Test]
        public void TestRestoreConstructorNullPointsThrowsNullReference()
        {
            Assert.Throws<NullReferenceException>(() => new MatchState(FirstRound, null));
        }

        [Test]
        public void TestRestoreConstructorEmptyPointsGivesZeroPoints()
        {
            var restored = new MatchState(FirstRound, new Dictionary<string, int>());

            Assert.That(restored.GetPoints(PlayerOne), Is.EqualTo(NoPoints));
        }

        private static RoundResult WinRound(string winner, int tries)
        {
            bool winnerIsPlayerOne = string.Equals(winner, PlayerOne, StringComparison.OrdinalIgnoreCase);
            string loser = winnerIsPlayerOne ? PlayerTwo : PlayerOne;
            return new RoundResult
            {
                WinnerUsername = winner,
                Players = new[]
                {
                    new OpponentProgress { Username = winner, Solved = true, TriesUsed = tries },
                    new OpponentProgress { Username = loser, Solved = false, TriesUsed = NoTries }
                }
            };
        }

        private static RoundResult TieRound()
        {
            return new RoundResult
            {
                WinnerUsername = null,
                Players = new[]
                {
                    new OpponentProgress { Username = PlayerOne, Solved = true, TriesUsed = FewerTries },
                    new OpponentProgress { Username = PlayerTwo, Solved = true, TriesUsed = FewerTries }
                }
            };
        }

        private static IReadOnlyDictionary<string, int> PointsFor(string username, int points)
        {
            return new Dictionary<string, int> { [username] = points };
        }
    }
}
