using MasterMind_Server.Contracts;
using MasterMind_Server.Repositories;
using MasterMind_Server.Repositories.ClassHelpers;
using MasterMind_Server.Repositories.Interfaces;
using MasterMind_Server.Services;
using MasterMind_Server.Services.MatchHelpers;
using MasterMind_Server.Tests.TestSupport;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Data.Entity.Core;
using System.Linq;
using System.Threading.Tasks;
using PlayerEntity = MasterMind_Server.Data.Player;

namespace MasterMind_Server.Tests
{
    [TestFixture]
    [NonParallelizable]
    public class MatchRoundCoordinatorTests
    {
        private const string HardDifficulty = "Hard";
        private const string EnigmaDifficulty = "Enigma";
        private const int UnknownRoomId = 0;
        private const int FirstRoundNumber = 1;
        private const int SecondRoundNumber = 2;
        private const int NoPoints = 0;
        private const int PointsWon = 1;
        private const int TriesFirst = 3;
        private const int TriesSecond = 5;
        private const int EnigmaMilliseconds = 10000;
        private const int PollIntervalMs = 20;

        private static readonly TimeSpan OneMinute = TimeSpan.FromMinutes(1);
        private static readonly TimeSpan PastDeadlineOffset = TimeSpan.FromMinutes(-1);
        private static readonly TimeSpan SettleWindow = TimeSpan.FromMilliseconds(300);

        private MatchRoundCoordinator coordinator;
        private PlayerEntity firstPlayer;
        private PlayerEntity secondPlayer;
        private Room room;
        private MatchRoomInfo info;
        private MatchCallbackProbe firstProbe;
        private MatchCallbackProbe secondProbe;

        [SetUp]
        public void SetUp()
        {
            TestDatabase.CleanupTestData();
            coordinator = new MatchRoundCoordinator();
            firstPlayer = TestDataFactory.CreatePlayer();
            secondPlayer = TestDataFactory.CreatePlayer();
            firstProbe = new MatchCallbackProbe();
            secondProbe = new MatchCallbackProbe();
            MatchCallbackRegistry.Subscribe(firstPlayer.username, firstProbe);
            MatchCallbackRegistry.Subscribe(secondPlayer.username, secondProbe);
        }

        [TearDown]
        public void TearDown()
        {
            if (room != null)
            {
                ResetRegistry(room.RoomId);
            }

            ResetRegistry(UnknownRoomId);
            MatchCallbackRegistry.Remove(firstPlayer.username);
            MatchCallbackRegistry.Remove(secondPlayer.username);
            TestDatabase.CleanupTestData();
        }

        [Test]
        public void TestBeginMatchOpensRound()
        {
            CreateTriesRoom();

            coordinator.BeginMatch(room.RoomId);

            Assert.That(MatchCallbackRegistry.GetRound(room.RoomId), Is.Not.Null);
        }

        [Test]
        public void TestBeginMatchCreatesMatch()
        {
            CreateTriesRoom();

            coordinator.BeginMatch(room.RoomId);

            Assert.That(MatchCallbackRegistry.GetMatch(room.RoomId), Is.Not.Null);
        }

        [Test]
        public void TestBeginMatchPersistsRound()
        {
            CreateTriesRoom();

            coordinator.BeginMatch(room.RoomId);

            Assert.That(Persisted(), Is.Not.Null);
        }

        [Test]
        public void TestBeginMatchStartsAtFirstRound()
        {
            CreateTriesRoom();

            coordinator.BeginMatch(room.RoomId);

            Assert.That(MatchCallbackRegistry.GetMatch(room.RoomId).RoundNumber, Is.EqualTo(FirstRoundNumber));
        }

        [Test]
        public void TestBeginMatchAgainResetsRoundNumber()
        {
            CreateTriesRoom();
            coordinator.BeginMatch(room.RoomId);
            coordinator.Resolve(info, WinnerResult(firstPlayer.username, TriesFirst));

            coordinator.BeginMatch(room.RoomId);

            Assert.That(MatchCallbackRegistry.GetMatch(room.RoomId).RoundNumber, Is.EqualTo(FirstRoundNumber));
        }

        [Test]
        public void TestBeginMatchUnknownRoomThrowsInvalidOperation()
        {
            Assert.Throws<InvalidOperationException>(() => coordinator.BeginMatch(UnknownRoomId));
        }

        [Test]
        public void TestResolveTieAwardsNoPoint()
        {
            CreateTriesRoom();
            coordinator.BeginMatch(room.RoomId);

            coordinator.Resolve(info, TieResult());

            var match = MatchCallbackRegistry.GetMatch(room.RoomId);

            Assert.That(match.GetPoints(firstPlayer.username), Is.EqualTo(NoPoints));
        }

        [Test]
        public void TestResolveTieKeepsRoundNumber()
        {
            CreateTriesRoom();
            coordinator.BeginMatch(room.RoomId);

            coordinator.Resolve(info, TieResult());

            Assert.That(MatchCallbackRegistry.GetMatch(room.RoomId).RoundNumber, Is.EqualTo(FirstRoundNumber));
        }

        [Test]
        public void TestResolveUnfinishedMatchSavesNewSecretCode()
        {
            CreateTriesRoom();
            coordinator.BeginMatch(room.RoomId);

            coordinator.Resolve(info, TieResult());

            Assert.DoesNotThrow(() => TestDatabase.GetSecretCode(room.RoomId));
        }

        [Test]
        public void TestResolveWinnerAwardsPoint()
        {
            CreateTriesRoom();
            coordinator.BeginMatch(room.RoomId);

            coordinator.Resolve(info, WinnerResult(firstPlayer.username, TriesFirst));

            var match = MatchCallbackRegistry.GetMatch(room.RoomId);

            Assert.That(match.GetPoints(firstPlayer.username), Is.EqualTo(PointsWon));
        }

        [Test]
        public void TestResolveWinnerAdvancesRoundNumber()
        {
            CreateTriesRoom();
            coordinator.BeginMatch(room.RoomId);

            coordinator.Resolve(info, WinnerResult(firstPlayer.username, TriesFirst));

            Assert.That(MatchCallbackRegistry.GetMatch(room.RoomId).RoundNumber, Is.EqualTo(SecondRoundNumber));
        }

        [Test]
        public void TestResolveWinnerPersistsRoundNumber()
        {
            CreateTriesRoom();
            coordinator.BeginMatch(room.RoomId);

            coordinator.Resolve(info, WinnerResult(firstPlayer.username, TriesFirst));

            Assert.That(Persisted().RoundNumber, Is.EqualTo(SecondRoundNumber));
        }

        [Test]
        public void TestResolveNotifiesFirstPlayer()
        {
            CreateTriesRoom();
            coordinator.BeginMatch(room.RoomId);

            coordinator.Resolve(info, WinnerResult(firstPlayer.username, TriesFirst));

            Assert.That(firstProbe.WaitForRoundResolved(TestDataFactory.CallbackTimeout), Is.True);
        }

        [Test]
        public void TestResolveNotifiesSecondPlayer()
        {
            CreateTriesRoom();
            coordinator.BeginMatch(room.RoomId);

            coordinator.Resolve(info, WinnerResult(firstPlayer.username, TriesFirst));

            Assert.That(secondProbe.WaitForRoundResolved(TestDataFactory.CallbackTimeout), Is.True);
        }

        [Test]
        public void TestResolveMatchOverRemovesPersistedRow()
        {
            CreateTriesRoom();
            coordinator.BeginMatch(room.RoomId);
            coordinator.Resolve(info, WinnerResult(firstPlayer.username, TriesFirst));

            coordinator.Resolve(info, WinnerResult(firstPlayer.username, TriesFirst));

            Assert.That(Persisted(), Is.Null);
        }

        [Test]
        public void TestResolveMatchOverSavesTriesRecord()
        {
            CreateTriesRoom();
            coordinator.BeginMatch(room.RoomId);
            coordinator.Resolve(info, WinnerResult(firstPlayer.username, TriesFirst));

            coordinator.Resolve(info, WinnerResult(firstPlayer.username, TriesFirst));

            Assert.That(TestDatabase.GetTriesRecords(firstPlayer.player_id), Is.EqualTo(new[] { TriesFirst }));
        }

        [Test]
        public void TestResolveMatchOverSnapshotReportsSavedPersonalRecord()
        {
            CreateTriesRoom();
            coordinator.BeginMatch(room.RoomId);
            coordinator.Resolve(info, WinnerResult(firstPlayer.username, TriesFirst));
            coordinator.Resolve(info, WinnerResult(firstPlayer.username, TriesFirst));

            var snapshot = new MatchService().GetMatchSnapshot(firstPlayer.username);

            Assert.That(snapshot.Scores[0].PersonalRecordStatus, Is.EqualTo(PersonalRecordStatus.Saved));
        }

        [Test]
        public void TestResolveTimeTrialMatchOverSnapshotReportsSavedPersonalRecord()
        {
            CreateTimeTrialRoom();
            coordinator.BeginMatch(room.RoomId);
            coordinator.Resolve(info, WinnerResult(firstPlayer.username, TriesFirst));
            coordinator.Resolve(info, WinnerResult(firstPlayer.username, TriesFirst));

            var snapshot = new MatchService().GetMatchSnapshot(firstPlayer.username);

            Assert.That(snapshot.Scores[0].PersonalRecordStatus, Is.EqualTo(PersonalRecordStatus.Saved));
        }

        [Test]
        public void TestResolveMatchOverSnapshotIsInactive()
        {
            CreateTriesRoom();
            coordinator.BeginMatch(room.RoomId);
            coordinator.Resolve(info, WinnerResult(firstPlayer.username, TriesFirst));
            coordinator.Resolve(info, WinnerResult(firstPlayer.username, TriesFirst));

            var snapshot = new MatchService().GetMatchSnapshot(firstPlayer.username);

            Assert.That(snapshot.IsActive, Is.False);
        }

        [Test]
        public void TestResolveMatchOverSnapshotReportsRecordSaveFailure()
        {
            CreateTriesRoom();
            coordinator = new MatchRoundCoordinator(new FailingRecordsRepository());
            coordinator.BeginMatch(room.RoomId);
            coordinator.Resolve(info, WinnerResult(firstPlayer.username, TriesFirst));
            coordinator.Resolve(info, WinnerResult(firstPlayer.username, TriesFirst));

            var snapshot = new MatchService().GetMatchSnapshot(firstPlayer.username);

            Assert.That(snapshot.Scores[0].PersonalRecordStatus, Is.EqualTo(PersonalRecordStatus.SaveFailed));
        }

        [Test]
        public void TestResolveRestoredMatchDoesNotSavePersonalRecord()
        {
            CreateTimeTrialRoom();
            coordinator.BeginMatch(room.RoomId);
            MatchCallbackRegistry.RestoreMatch(room.RoomId, RestoredMatchState());
            coordinator.Resolve(info, WinnerResult(firstPlayer.username, TriesFirst));
            coordinator.Resolve(info, WinnerResult(firstPlayer.username, TriesFirst));

            Assert.That(TestDatabase.GetTimeRecords(firstPlayer.player_id), Is.Empty);
        }

        [Test]
        public void TestResolveRestoredMatchSnapshotReportsNoRecordSaved()
        {
            CreateTimeTrialRoom();
            coordinator.BeginMatch(room.RoomId);
            MatchCallbackRegistry.RestoreMatch(room.RoomId, RestoredMatchState());
            coordinator.Resolve(info, WinnerResult(firstPlayer.username, TriesFirst));
            coordinator.Resolve(info, WinnerResult(firstPlayer.username, TriesFirst));

            var snapshot = new MatchService().GetMatchSnapshot(firstPlayer.username);

            Assert.That(snapshot.Scores[0].PersonalRecordStatus, Is.EqualTo(PersonalRecordStatus.NotSaved));
        }

        [Test]
        public void TestResolveRestoredMatchResultReportsNoRecordSaved()
        {
            CreateTimeTrialRoom();
            coordinator.BeginMatch(room.RoomId);
            MatchCallbackRegistry.RestoreMatch(room.RoomId, RestoredMatchState());
            coordinator.Resolve(info, WinnerResult(firstPlayer.username, TriesFirst));
            var finalResult = WinnerResult(firstPlayer.username, TriesFirst);

            coordinator.Resolve(info, finalResult);

            Assert.That(finalResult.Scores[0].PersonalRecordStatus, Is.EqualTo(PersonalRecordStatus.NotSaved));
        }

        [Test]
        public void TestResolveMatchOverKeepsBestTriesRecord()
        {
            CreateTriesRoom();
            coordinator.BeginMatch(room.RoomId);
            coordinator.Resolve(info, WinnerResult(firstPlayer.username, TriesSecond));

            coordinator.Resolve(info, WinnerResult(firstPlayer.username, TriesFirst));

            Assert.That(TestDatabase.GetTriesRecords(firstPlayer.player_id), Is.EqualTo(new[] { TriesFirst }));
        }

        [Test]
        public void TestResolveMatchOverTimeTrialSavesTimeRecord()
        {
            CreateTimeTrialRoom();
            coordinator.BeginMatch(room.RoomId);
            coordinator.Resolve(info, WinnerResult(firstPlayer.username, TriesFirst));

            coordinator.Resolve(info, WinnerResult(firstPlayer.username, TriesFirst));

            Assert.That(TestDatabase.GetTimeRecords(firstPlayer.player_id), Is.Not.Empty);
        }

        [Test]
        public void TestMarkReadySinglePlayerKeepsClockStopped()
        {
            CreateTimeTrialRoom();
            coordinator.BeginMatch(room.RoomId);

            coordinator.MarkReady(info, firstPlayer.username);

            Assert.That(MatchCallbackRegistry.IsClockRunning(room.RoomId), Is.False);
        }

        [Test]
        public void TestMarkReadyBothPlayersStartsClock()
        {
            StartTimeTrialClock();

            Assert.That(MatchCallbackRegistry.IsClockRunning(room.RoomId), Is.True);
        }

        [Test]
        public void TestMarkReadyBothPlayersPersistsDeadline()
        {
            StartTimeTrialClock();

            Assert.That(Persisted().DeadlineUtc, Is.Not.Null);
        }

        [Test]
        public void TestMarkReadyBothPlayersNotifiesStart()
        {
            StartTimeTrialClock();

            Assert.That(firstProbe.WaitForTimeTrialStarted(TestDataFactory.CallbackTimeout), Is.True);
        }

        [Test]
        public void TestMarkReadyBothPlayersReportsRemainingWithinDuration()
        {
            StartTimeTrialClock();
            secondProbe.WaitForTimeTrialStarted(TestDataFactory.CallbackTimeout);

            Assert.That(secondProbe.LastRemainingMs, Is.InRange(1, EnigmaMilliseconds));
        }

        [Test]
        public void TestMarkReadySamePlayerTwiceKeepsClockStopped()
        {
            CreateTimeTrialRoom();
            coordinator.BeginMatch(room.RoomId);
            coordinator.MarkReady(info, firstPlayer.username);

            coordinator.MarkReady(info, firstPlayer.username);

            Assert.That(MatchCallbackRegistry.IsClockRunning(room.RoomId), Is.False);
        }

        [Test]
        public void TestMarkReadyWhileRunningKeepsDeadline()
        {
            StartTimeTrialClock();
            var deadline = Persisted().DeadlineUtc;

            coordinator.MarkReady(info, firstPlayer.username);

            Assert.That(Persisted().DeadlineUtc, Is.EqualTo(deadline));
        }

        [Test]
        public void TestCancelForLostConnectionWithoutRoundDoesNotThrow()
        {
            CreateTriesRoom();

            Assert.DoesNotThrow(() => coordinator.CancelForLostConnection(Participation(), firstPlayer.username));
        }

        [Test]
        public void TestCancelForLostConnectionOpenRoundRemovesRound()
        {
            CreateTriesRoom();
            coordinator.BeginMatch(room.RoomId);

            coordinator.CancelForLostConnection(Participation(), firstPlayer.username);

            Assert.That(MatchCallbackRegistry.GetRound(room.RoomId), Is.Null);
        }

        [Test]
        public void TestCancelForLostConnectionOpenRoundDeletesPersistedRow()
        {
            CreateTriesRoom();
            coordinator.BeginMatch(room.RoomId);

            coordinator.CancelForLostConnection(Participation(), firstPlayer.username);

            Assert.That(Persisted(), Is.Null);
        }

        [Test]
        public void TestCancelForLostConnectionNotifiesOpponentLost()
        {
            CreateTriesRoom();
            coordinator.BeginMatch(room.RoomId);

            coordinator.CancelForLostConnection(Participation(), firstPlayer.username);

            Assert.That(WaitUntil(() => secondProbe.LastConnectionLostUsername != null), Is.True);
        }

        [Test]
        public void TestCancelForLostConnectionNotifiesLostUsername()
        {
            CreateTriesRoom();
            coordinator.BeginMatch(room.RoomId);
            coordinator.CancelForLostConnection(Participation(), firstPlayer.username);
            WaitUntil(() => secondProbe.LastConnectionLostUsername != null);

            Assert.That(secondProbe.LastConnectionLostUsername, Is.EqualTo(firstPlayer.username));
        }

        [Test]
        public void TestCancelForLostConnectionResolvedRoundKeepsRound()
        {
            CreateTriesRoom();
            coordinator.BeginMatch(room.RoomId);
            MatchCallbackRegistry.RecordFinish(room.RoomId, Progress(firstPlayer.username, TriesFirst, true));
            MatchCallbackRegistry.RecordFinish(room.RoomId, Progress(secondPlayer.username, TriesSecond, true));

            coordinator.CancelForLostConnection(Participation(), firstPlayer.username);

            Assert.That(MatchCallbackRegistry.GetRound(room.RoomId), Is.Not.Null);
        }

        [Test]
        public async Task TestResumeClockFutureDeadlineKeepsRound()
        {
            CreateTimeTrialRoom();
            RestoreRound(DateTime.UtcNow.Add(OneMinute));
            var previous = MatchCallbackRegistry.GetRound(room.RoomId);

            MatchRoundCoordinator.ResumeClock(room.RoomId, DateTime.UtcNow.Add(OneMinute));
            await Task.Delay(SettleWindow);

            Assert.That(MatchCallbackRegistry.GetRound(room.RoomId), Is.SameAs(previous));
        }

        [Test]
        public void TestResumeClockPastDeadlineReplacesRound()
        {
            CreateTimeTrialRoom();
            var expiredDeadline = DateTime.UtcNow.Add(PastDeadlineOffset);
            RestoreRound(expiredDeadline);
            var previous = MatchCallbackRegistry.GetRound(room.RoomId);

            MatchRoundCoordinator.ResumeClock(room.RoomId, expiredDeadline);

            Assert.That(WaitUntil(() => MatchCallbackRegistry.GetRound(room.RoomId) != previous), Is.True);
        }

        [Test]
        public void TestOnTimeExpiredUnknownRoomDoesNotThrow()
        {
            Assert.DoesNotThrow(() => coordinator.OnTimeExpired(UnknownRoomId));
        }

        [Test]
        public void TestOnTimeExpiredWithoutRoundDoesNotThrow()
        {
            CreateTimeTrialRoom();

            Assert.DoesNotThrow(() => coordinator.OnTimeExpired(room.RoomId));
        }

        [Test]
        public void TestOnTimeExpiredExpiredRoundReplacesRound()
        {
            CreateTimeTrialRoom();
            RestoreRound(DateTime.UtcNow.Add(PastDeadlineOffset));
            var previous = MatchCallbackRegistry.GetRound(room.RoomId);

            coordinator.OnTimeExpired(room.RoomId);

            Assert.That(MatchCallbackRegistry.GetRound(room.RoomId), Is.Not.SameAs(previous));
        }

        private void CreateTriesRoom()
        {
            CreateRoom(TestDataFactory.DefaultGamemode, HardDifficulty);
        }

        private void CreateTimeTrialRoom()
        {
            CreateRoom(TimeTrialRules.TimeTrialGameMode, EnigmaDifficulty);
        }

        private void CreateRoom(string gamemode, string difficulty)
        {
            var newRoom = MatchTestRoom.BuildRoom(firstPlayer.username, gamemode, difficulty);
            room = MatchTestRoom.CreateReadyRoom(newRoom, secondPlayer.username);
            info = new MatchRepository().GetRoomInfo(room.RoomId);
        }

        private void StartTimeTrialClock()
        {
            CreateTimeTrialRoom();
            coordinator.BeginMatch(room.RoomId);
            coordinator.MarkReady(info, firstPlayer.username);
            coordinator.MarkReady(info, secondPlayer.username);
        }

        private void RestoreRound(DateTime deadlineUtc)
        {
            var record = new MatchRoundRecord
            {
                RoomId = room.RoomId,
                StartedAtUtc = deadlineUtc.AddMinutes(-1),
                DeadlineUtc = deadlineUtc
            };
            MatchCallbackRegistry.RestoreRound(room.RoomId, RoundState.Restore(record, info));
        }

        private MatchParticipation Participation()
        {
            return new MatchRepository().GetParticipation(firstPlayer.username);
        }

        private static MatchState RestoredMatchState()
        {
            return new MatchState(FirstRoundNumber, new Dictionary<string, int>());
        }

        private MatchRoundRecord Persisted()
        {
            return new MatchRoundStateRepository().GetAll().SingleOrDefault(record => record.RoomId == room.RoomId);
        }

        private RoundResult WinnerResult(string winner, int tries)
        {
            return new RoundResult
            {
                WinnerUsername = winner,
                Players = new[]
                {
                    Progress(firstPlayer.username, tries, winner == firstPlayer.username),
                    Progress(secondPlayer.username, TriesSecond, winner == secondPlayer.username)
                }
            };
        }

        private RoundResult TieResult()
        {
            return new RoundResult
            {
                WinnerUsername = null,
                Players = new[]
                {
                    Progress(firstPlayer.username, TriesFirst, false),
                    Progress(secondPlayer.username, TriesSecond, false)
                }
            };
        }

        private static OpponentProgress Progress(string username, int tries, bool solved)
        {
            return new OpponentProgress { Username = username, TriesUsed = tries, Solved = solved };
        }

        private static bool WaitUntil(Func<bool> condition)
        {
            var deadline = DateTime.UtcNow + TestDataFactory.CallbackTimeout;
            while (!condition())
            {
                if (DateTime.UtcNow > deadline)
                {
                    return false;
                }

                System.Threading.Thread.Sleep(PollIntervalMs);
            }

            return true;
        }

        private static void ResetRegistry(int roomId)
        {
            MatchRoundScheduler.Cancel(roomId);
            MatchCallbackRegistry.TryCancelMatch(roomId);
            MatchCallbackRegistry.TryAbandonRound(roomId);
        }

        private sealed class FailingRecordsRepository : IRecordsRepository
        {
            public IReadOnlyCollection<string> SaveTriesRecords(IReadOnlyDictionary<string, int> bestTriesByUsername)
            {
                throw new EntityException("Record persistence failed.");
            }

            public IReadOnlyCollection<string> SaveTimeRecords(IReadOnlyDictionary<string, int> bestSecondsByUsername)
            {
                throw new EntityException("Record persistence failed.");
            }
        }
    }
}
