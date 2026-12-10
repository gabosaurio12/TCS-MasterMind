using MasterMind_Server.Contracts;
using MasterMind_Server.Repositories.ClassHelpers;
using MasterMind_Server.Services.MatchHelpers;
using NUnit.Framework;
using System;

namespace MasterMind_Server.Tests
{
    [TestFixture]
    public class RoundStateTests
    {
        private const string PlayerOne = "alpha";
        private const string PlayerTwo = "bravo";
        private const string Outsider = "charlie";
        private const int OneMinuteMs = 60000;
        private const int BackdateSeconds = 10;
        private const int MinimumElapsedSeconds = 10;
        private const int MaximumElapsedSeconds = 12;
        private const int TriesFirst = 3;
        private const int TriesSecond = 5;
        private const int RestoredTries = 4;
        private const int TwoTries = 2;
        private const int OneTry = 1;
        private const int NoTries = 0;
        private const int TwoPlayers = 2;
        private const int ElapsedFloor = 1;

        private static readonly TimeSpan OneMinute = TimeSpan.FromMinutes(1);
        private static readonly TimeSpan NoDuration = TimeSpan.Zero;
        private static readonly TimeSpan NegativeDuration = TimeSpan.FromMinutes(-1);
        private static readonly TimeSpan ToleranceDuration = TimeSpan.FromMilliseconds(50);

        private RoundState round;

        [SetUp]
        public void SetUp()
        {
            round = new RoundState();
        }

        [Test]
        public void TestIsResolvedFalseByDefault()
        {
            Assert.That(round.IsResolved, Is.False);
        }

        [Test]
        public void TestTryStartClockSinglePlayerReturnsFalse()
        {
            Assert.That(round.TryStartClock(PlayerOne, OneMinute), Is.False);
        }

        [Test]
        public void TestTryStartClockSinglePlayerKeepsClockStopped()
        {
            round.TryStartClock(PlayerOne, OneMinute);

            Assert.That(round.IsClockRunning, Is.False);
        }

        [Test]
        public void TestTryStartClockSecondPlayerReturnsTrue()
        {
            round.TryStartClock(PlayerOne, OneMinute);

            Assert.That(round.TryStartClock(PlayerTwo, OneMinute), Is.True);
        }

        [Test]
        public void TestTryStartClockBothPlayersStartsClock()
        {
            StartClock(OneMinute);

            Assert.That(round.IsClockRunning, Is.True);
        }

        [Test]
        public void TestTryStartClockSetsStartedAtUtc()
        {
            StartClock(OneMinute);

            Assert.That(round.StartedAtUtc, Is.Not.Null);
        }

        [Test]
        public void TestTryStartClockSetsDeadlineAfterDuration()
        {
            StartClock(OneMinute);

            Assert.That(round.DeadlineUtc.Value - round.StartedAtUtc.Value, Is.EqualTo(OneMinute));
        }

        [Test]
        public void TestTryStartClockAfterStartReturnsFalse()
        {
            StartClock(OneMinute);

            Assert.That(round.TryStartClock(PlayerOne, OneMinute), Is.False);
        }

        [Test]
        public void TestTryStartClockSamePlayerTwiceReturnsFalse()
        {
            round.TryStartClock(PlayerOne, OneMinute);

            Assert.That(round.TryStartClock(PlayerOne.ToUpperInvariant(), OneMinute), Is.False);
        }

        [Test]
        public void TestTryStartClockResolvedRoundReturnsFalse()
        {
            ResolveByFinishing();
            round.TryStartClock(PlayerOne, OneMinute);

            Assert.That(round.TryStartClock(PlayerTwo, OneMinute), Is.False);
        }

        [Test]
        public void TestTryStartClockZeroDurationRemainingIsZero()
        {
            StartClock(NoDuration);

            Assert.That(round.GetRemainingMs(), Is.EqualTo(0));
        }

        [Test]
        public void TestTryStartClockNegativeDurationRemainingIsZero()
        {
            StartClock(NegativeDuration);

            Assert.That(round.GetRemainingMs(), Is.EqualTo(0));
        }

        [Test]
        public void TestSolveFirstWithoutClockIsPending()
        {
            var result = round.SolveFirst(Progress(PlayerOne, OneTry, true), PlayerTwo);

            Assert.That(RoundState.IsPending(result), Is.True);
        }

        [Test]
        public void TestSolveFirstWithClockReturnsWinner()
        {
            StartClock(OneMinute);

            var result = round.SolveFirst(Progress(PlayerOne, OneTry, true), PlayerTwo);

            Assert.That(result.WinnerUsername, Is.EqualTo(PlayerOne));
        }

        [Test]
        public void TestSolveFirstWithClockMarksWinnerSolved()
        {
            StartClock(OneMinute);

            var result = round.SolveFirst(Progress(PlayerOne, OneTry, true), PlayerTwo);

            Assert.That(result.Players[0].Solved, Is.True);
        }

        [Test]
        public void TestSolveFirstWithClockMarksOpponentUnsolved()
        {
            StartClock(OneMinute);

            var result = round.SolveFirst(Progress(PlayerOne, OneTry, true), PlayerTwo);

            Assert.That(result.Players[1].Solved, Is.False);
        }

        [Test]
        public void TestSolveFirstWithClockReportsOpponentTries()
        {
            StartClock(OneMinute);
            round.CountTry(PlayerTwo);
            round.CountTry(PlayerTwo);

            var result = round.SolveFirst(Progress(PlayerOne, OneTry, true), PlayerTwo);

            Assert.That(result.Players[1].TriesUsed, Is.EqualTo(TwoTries));
        }

        [Test]
        public void TestSolveFirstWithClockResolvesRound()
        {
            StartClock(OneMinute);

            round.SolveFirst(Progress(PlayerOne, OneTry, true), PlayerTwo);

            Assert.That(round.IsResolved, Is.True);
        }

        [Test]
        public void TestSolveFirstTwiceSecondIsPending()
        {
            StartClock(OneMinute);
            round.SolveFirst(Progress(PlayerOne, OneTry, true), PlayerTwo);

            var result = round.SolveFirst(Progress(PlayerTwo, OneTry, true), PlayerOne);

            Assert.That(RoundState.IsPending(result), Is.True);
        }

        [Test]
        public void TestExpireWithoutClockIsPending()
        {
            var result = round.Expire(PlayerOne, PlayerTwo);

            Assert.That(RoundState.IsPending(result), Is.True);
        }

        [Test]
        public void TestExpireBeforeDeadlineIsPending()
        {
            StartClock(OneMinute);

            var result = round.Expire(PlayerOne, PlayerTwo);

            Assert.That(RoundState.IsPending(result), Is.True);
        }

        [Test]
        public void TestExpireZeroDurationReturnsTwoPlayers()
        {
            StartClock(NoDuration);

            var result = round.Expire(PlayerOne, PlayerTwo);

            Assert.That(result.Players.Length, Is.EqualTo(TwoPlayers));
        }

        [Test]
        public void TestExpireZeroDurationHasNoWinner()
        {
            StartClock(NoDuration);

            var result = round.Expire(PlayerOne, PlayerTwo);

            Assert.That(result.WinnerUsername, Is.Null);
        }

        [Test]
        public void TestExpireWithinToleranceReturnsTwoPlayers()
        {
            StartClock(ToleranceDuration);

            var result = round.Expire(PlayerOne, PlayerTwo);

            Assert.That(result.Players.Length, Is.EqualTo(TwoPlayers));
        }

        [Test]
        public void TestExpireTwiceSecondIsPending()
        {
            StartClock(NoDuration);
            round.Expire(PlayerOne, PlayerTwo);

            var result = round.Expire(PlayerOne, PlayerTwo);

            Assert.That(RoundState.IsPending(result), Is.True);
        }

        [Test]
        public void TestExpireAfterSolveFirstIsPending()
        {
            StartClock(NoDuration);
            round.SolveFirst(Progress(PlayerOne, OneTry, true), PlayerTwo);

            var result = round.Expire(PlayerOne, PlayerTwo);

            Assert.That(RoundState.IsPending(result), Is.True);
        }

        [Test]
        public void TestCountTryFirstReturnsOne()
        {
            Assert.That(round.CountTry(PlayerOne), Is.EqualTo(OneTry));
        }

        [Test]
        public void TestCountTrySecondReturnsTwo()
        {
            round.CountTry(PlayerOne);

            Assert.That(round.CountTry(PlayerOne), Is.EqualTo(TwoTries));
        }

        [Test]
        public void TestCountTryCaseInsensitiveAccumulates()
        {
            round.CountTry(PlayerOne.ToUpperInvariant());

            Assert.That(round.CountTry(PlayerOne), Is.EqualTo(TwoTries));
        }

        [Test]
        public void TestCountTryOtherPlayerStartsAtOne()
        {
            round.CountTry(PlayerOne);
            round.CountTry(PlayerOne);

            Assert.That(round.CountTry(PlayerTwo), Is.EqualTo(OneTry));
        }

        [Test]
        public void TestCountTryAfterFinishReturnsZero()
        {
            round.Finish(Progress(PlayerOne, OneTry, true));

            Assert.That(round.CountTry(PlayerOne), Is.EqualTo(NoTries));
        }

        [Test]
        public void TestFinishSinglePlayerIsPending()
        {
            var result = round.Finish(Progress(PlayerOne, OneTry, true));

            Assert.That(RoundState.IsPending(result), Is.True);
        }

        [Test]
        public void TestFinishBothSolvedFewerTriesWinsWhenFinishedFirst()
        {
            round.Finish(Progress(PlayerOne, TriesFirst, true));

            var result = round.Finish(Progress(PlayerTwo, TriesSecond, true));

            Assert.That(result.WinnerUsername, Is.EqualTo(PlayerOne));
        }

        [Test]
        public void TestFinishBothSolvedFewerTriesWinsWhenFinishedLast()
        {
            round.Finish(Progress(PlayerOne, TriesSecond, true));

            var result = round.Finish(Progress(PlayerTwo, TriesFirst, true));

            Assert.That(result.WinnerUsername, Is.EqualTo(PlayerTwo));
        }

        [Test]
        public void TestFinishBothSolvedSameTriesIsTie()
        {
            round.Finish(Progress(PlayerOne, TriesFirst, true));

            var result = round.Finish(Progress(PlayerTwo, TriesFirst, true));

            Assert.That(result.WinnerUsername, Is.Null);
        }

        [Test]
        public void TestFinishOnlyFirstSolvedWins()
        {
            round.Finish(Progress(PlayerOne, TriesFirst, true));

            var result = round.Finish(Progress(PlayerTwo, TriesSecond, false));

            Assert.That(result.WinnerUsername, Is.EqualTo(PlayerOne));
        }

        [Test]
        public void TestFinishOnlySecondSolvedWins()
        {
            round.Finish(Progress(PlayerOne, TriesFirst, false));

            var result = round.Finish(Progress(PlayerTwo, TriesSecond, true));

            Assert.That(result.WinnerUsername, Is.EqualTo(PlayerTwo));
        }

        [Test]
        public void TestFinishNoneSolvedIsTie()
        {
            round.Finish(Progress(PlayerOne, TriesFirst, false));

            var result = round.Finish(Progress(PlayerTwo, TriesSecond, false));

            Assert.That(result.WinnerUsername, Is.Null);
        }

        [Test]
        public void TestFinishResultHasTwoPlayers()
        {
            round.Finish(Progress(PlayerOne, TriesFirst, true));

            var result = round.Finish(Progress(PlayerTwo, TriesSecond, true));

            Assert.That(result.Players.Length, Is.EqualTo(TwoPlayers));
        }

        [Test]
        public void TestFinishSetsIsResolvedWhenBothFinish()
        {
            round.Finish(Progress(PlayerOne, TriesFirst, true));
            round.Finish(Progress(PlayerTwo, TriesSecond, true));

            Assert.That(round.IsResolved, Is.True);
        }

        [Test]
        public void TestFinishSamePlayerTwiceIsPending()
        {
            round.Finish(Progress(PlayerOne, TriesFirst, true));

            var result = round.Finish(Progress(PlayerOne, TriesFirst, true));

            Assert.That(RoundState.IsPending(result), Is.True);
        }

        [Test]
        public void TestFinishSamePlayerDifferentCaseIsPending()
        {
            round.Finish(Progress(PlayerOne, TriesFirst, true));

            var result = round.Finish(Progress(PlayerOne.ToUpperInvariant(), TriesFirst, true));

            Assert.That(RoundState.IsPending(result), Is.True);
        }

        [Test]
        public void TestFinishAfterResolvedIsPending()
        {
            ResolveByFinishing();

            var result = round.Finish(Progress(Outsider, OneTry, true));

            Assert.That(RoundState.IsPending(result), Is.True);
        }

        [Test]
        public void TestGetFirstFinishedWithoutFinishesReturnsNull()
        {
            Assert.That(round.GetFirstFinished(), Is.Null);
        }

        [Test]
        public void TestGetFirstFinishedReturnsFinishedPlayer()
        {
            round.Finish(Progress(PlayerOne, TriesFirst, true));

            Assert.That(round.GetFirstFinished().Username, Is.EqualTo(PlayerOne));
        }

        [Test]
        public void TestGetElapsedSecondsWithoutStartReturnsFloor()
        {
            Assert.That(round.GetElapsedSeconds(), Is.EqualTo(ElapsedFloor));
        }

        [Test]
        public void TestGetElapsedSecondsJustStartedReturnsFloor()
        {
            StartClock(OneMinute);

            Assert.That(round.GetElapsedSeconds(), Is.EqualTo(ElapsedFloor));
        }

        [Test]
        public void TestGetElapsedSecondsRestoredRoundRoundsUp()
        {
            var record = BuildRecord(DateTime.UtcNow.AddSeconds(-BackdateSeconds), null);
            var restored = RoundState.Restore(record, BuildInfo(NoTries, NoTries));

            Assert.That(
                restored.GetElapsedSeconds(),
                Is.InRange(MinimumElapsedSeconds, MaximumElapsedSeconds));
        }

        [Test]
        public void TestGetRemainingMsWithoutClockReturnsZero()
        {
            Assert.That(round.GetRemainingMs(), Is.EqualTo(0));
        }

        [Test]
        public void TestGetRemainingMsRunningClockIsPositive()
        {
            StartClock(OneMinute);

            Assert.That(round.GetRemainingMs(), Is.InRange(ElapsedFloor, OneMinuteMs));
        }

        [Test]
        public void TestGetRemainingMsExpiredDeadlineReturnsZero()
        {
            var record = BuildRecord(DateTime.UtcNow.AddMinutes(-2), DateTime.UtcNow.AddMinutes(-1));
            var restored = RoundState.Restore(record, BuildInfo(NoTries, NoTries));

            Assert.That(restored.GetRemainingMs(), Is.EqualTo(0));
        }

        [Test]
        public void TestRestoreRunningClockIsRunning()
        {
            var record = BuildRecord(DateTime.UtcNow, DateTime.UtcNow.AddMinutes(1));
            var restored = RoundState.Restore(record, BuildInfo(NoTries, NoTries));

            Assert.That(restored.IsClockRunning, Is.True);
        }

        [Test]
        public void TestRestoreSetsStartedAtUtc()
        {
            var started = DateTime.UtcNow.AddSeconds(-BackdateSeconds);
            var record = BuildRecord(started, null);
            var restored = RoundState.Restore(record, BuildInfo(NoTries, NoTries));

            Assert.That(restored.StartedAtUtc, Is.EqualTo(started));
        }

        [Test]
        public void TestRestoreSetsPlayerOneTries()
        {
            var record = BuildRecord(null, null);
            var restored = RoundState.Restore(record, BuildInfo(RestoredTries, NoTries));

            Assert.That(restored.CountTry(PlayerOne), Is.EqualTo(RestoredTries + OneTry));
        }

        [Test]
        public void TestRestoreSetsPlayerTwoTries()
        {
            var record = BuildRecord(null, null);
            var restored = RoundState.Restore(record, BuildInfo(NoTries, RestoredTries));

            Assert.That(restored.CountTry(PlayerTwo), Is.EqualTo(RestoredTries + OneTry));
        }

        [Test]
        public void TestRestoreWithFinishedPlayerReturnsFirstFinished()
        {
            var record = BuildRecord(null, null);
            record.FinishedUsername = PlayerOne;
            var restored = RoundState.Restore(record, BuildInfo(NoTries, NoTries));

            Assert.That(restored.GetFirstFinished().Username, Is.EqualTo(PlayerOne));
        }

        [Test]
        public void TestRestoreWithFinishedSolvedKeepsSolvedFlag()
        {
            var record = BuildRecord(null, null);
            record.FinishedUsername = PlayerOne;
            record.FinishedSolved = true;
            var restored = RoundState.Restore(record, BuildInfo(NoTries, NoTries));

            Assert.That(restored.GetFirstFinished().Solved, Is.True);
        }

        [Test]
        public void TestRestoreWithoutFinishedPlayerHasNoFinished()
        {
            var record = BuildRecord(null, null);
            var restored = RoundState.Restore(record, BuildInfo(NoTries, NoTries));

            Assert.That(restored.GetFirstFinished(), Is.Null);
        }

        [Test]
        public void TestRestoreNullPlayerTwoUsernameThrowsArgumentNull()
        {
            var info = new MatchRoomInfo { PlayerOneUsername = PlayerOne, PlayerTwoUsername = null };

            Assert.Throws<ArgumentNullException>(() => RoundState.Restore(BuildRecord(null, null), info));
        }

        [Test]
        public void TestRestoreNullRecordThrowsNullReference()
        {
            Assert.Throws<NullReferenceException>(() => RoundState.Restore(null, BuildInfo(NoTries, NoTries)));
        }

        [Test]
        public void TestCreatePendingResultPlayersIsEmpty()
        {
            Assert.That(RoundState.CreatePendingResult().Players, Is.Empty);
        }

        [Test]
        public void TestCreatePendingResultIsPending()
        {
            Assert.That(RoundState.IsPending(RoundState.CreatePendingResult()), Is.True);
        }

        [Test]
        public void TestIsPendingWithPlayersReturnsFalse()
        {
            var result = new RoundResult { Players = new[] { Progress(PlayerOne, OneTry, true) } };

            Assert.That(RoundState.IsPending(result), Is.False);
        }

        [Test]
        public void TestIsPendingNullPlayersThrowsNullReference()
        {
            Assert.Throws<NullReferenceException>(() => RoundState.IsPending(new RoundResult()));
        }

        private void StartClock(TimeSpan duration)
        {
            round.TryStartClock(PlayerOne, duration);
            round.TryStartClock(PlayerTwo, duration);
        }

        private void ResolveByFinishing()
        {
            round.Finish(Progress(PlayerOne, TriesFirst, true));
            round.Finish(Progress(PlayerTwo, TriesSecond, true));
        }

        private static OpponentProgress Progress(string username, int tries, bool solved)
        {
            return new OpponentProgress { Username = username, TriesUsed = tries, Solved = solved };
        }

        private static MatchRoundRecord BuildRecord(DateTime? started, DateTime? deadline)
        {
            return new MatchRoundRecord { StartedAtUtc = started, DeadlineUtc = deadline };
        }

        private static MatchRoomInfo BuildInfo(int playerOneTries, int playerTwoTries)
        {
            return new MatchRoomInfo
            {
                PlayerOneUsername = PlayerOne,
                PlayerTwoUsername = PlayerTwo,
                PlayerOneTries = playerOneTries,
                PlayerTwoTries = playerTwoTries
            };
        }
    }
}
