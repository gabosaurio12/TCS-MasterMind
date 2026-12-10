using MasterMind_Server.Contracts;
using MasterMind_Server.Repositories;
using MasterMind_Server.Repositories.ClassHelpers;
using MasterMind_Server.Services.MatchHelpers;
using MasterMind_Server.Tests.TestSupport;
using NUnit.Framework;
using System;
using System.Linq;
using PlayerEntity = MasterMind_Server.Data.Player;

namespace MasterMind_Server.Tests
{
    [TestFixture]
    [NonParallelizable]
    public class MatchRoundPersistenceTests
    {
        private const string HardDifficulty = "Hard";
        private const int FirstRoundNumber = 1;
        private const int SecondRoundNumber = 2;
        private const int PointsWon = 1;
        private const int TriesFirst = 3;
        private const int TriesSecond = 5;
        private const int NoTries = 0;
        private const int SingleRow = 1;
        private const int NoRows = 0;

        private static readonly TimeSpan OneMinute = TimeSpan.FromMinutes(1);

        private MatchRoundPersistence persistence;
        private PlayerEntity firstPlayer;
        private PlayerEntity secondPlayer;
        private Room room;
        private MatchRoomInfo info;

        [SetUp]
        public void SetUp()
        {
            TestDatabase.CleanupTestData();
            persistence = new MatchRoundPersistence();
            firstPlayer = TestDataFactory.CreatePlayer();
            secondPlayer = TestDataFactory.CreatePlayer();
            var newRoom = MatchTestRoom.BuildRoom(
                firstPlayer.username, TestDataFactory.DefaultGamemode, HardDifficulty);
            room = MatchTestRoom.CreateReadyRoom(newRoom, secondPlayer.username);
            info = new MatchRepository().GetRoomInfo(room.RoomId);
        }

        [TearDown]
        public void TearDown()
        {
            ResetRegistry(room.RoomId);
            TestDatabase.CleanupTestData();
        }

        [Test]
        public void TestSaveWithoutMatchWritesNothing()
        {
            MatchCallbackRegistry.OpenRound(room.RoomId);

            persistence.Save(info);

            Assert.That(CountPersisted(), Is.EqualTo(NoRows));
        }

        [Test]
        public void TestSaveWithoutRoundWritesNothing()
        {
            MatchCallbackRegistry.StartMatch(room.RoomId);

            persistence.Save(info);

            Assert.That(CountPersisted(), Is.EqualTo(NoRows));
        }

        [Test]
        public void TestSaveWithMatchAndRoundWritesRow()
        {
            OpenMatchAndRound();

            persistence.Save(info);

            Assert.That(CountPersisted(), Is.EqualTo(SingleRow));
        }

        [Test]
        public void TestSaveStoresStartingRoundNumber()
        {
            OpenMatchAndRound();

            persistence.Save(info);

            Assert.That(Persisted().RoundNumber, Is.EqualTo(FirstRoundNumber));
        }

        [Test]
        public void TestSaveStoresPlayerOnePointsAfterWin()
        {
            OpenMatchAndRound();
            MatchCallbackRegistry.ApplyRoundOutcome(room.RoomId, WinnerResult(firstPlayer.username));

            persistence.Save(info);

            Assert.That(Persisted().PlayerOnePoints, Is.EqualTo(PointsWon));
        }

        [Test]
        public void TestSaveStoresPlayerTwoPointsAfterWin()
        {
            OpenMatchAndRound();
            MatchCallbackRegistry.ApplyRoundOutcome(room.RoomId, WinnerResult(secondPlayer.username));

            persistence.Save(info);

            Assert.That(Persisted().PlayerTwoPoints, Is.EqualTo(PointsWon));
        }

        [Test]
        public void TestSaveStoresAdvancedRoundNumberAfterWin()
        {
            OpenMatchAndRound();
            MatchCallbackRegistry.ApplyRoundOutcome(room.RoomId, WinnerResult(firstPlayer.username));

            persistence.Save(info);

            Assert.That(Persisted().RoundNumber, Is.EqualTo(SecondRoundNumber));
        }

        [Test]
        public void TestSaveStoresFinishedUsername()
        {
            OpenMatchAndRound();
            MatchCallbackRegistry.RecordFinish(room.RoomId, Progress(firstPlayer.username, TriesFirst, true));

            persistence.Save(info);

            Assert.That(Persisted().FinishedUsername, Is.EqualTo(firstPlayer.username));
        }

        [Test]
        public void TestSaveStoresFinishedSolvedFlag()
        {
            OpenMatchAndRound();
            MatchCallbackRegistry.RecordFinish(room.RoomId, Progress(firstPlayer.username, TriesFirst, true));

            persistence.Save(info);

            Assert.That(Persisted().FinishedSolved, Is.True);
        }

        [Test]
        public void TestSaveStoresFinishedTries()
        {
            OpenMatchAndRound();
            MatchCallbackRegistry.RecordFinish(room.RoomId, Progress(firstPlayer.username, TriesFirst, true));

            persistence.Save(info);

            Assert.That(Persisted().FinishedTries, Is.EqualTo(TriesFirst));
        }

        [Test]
        public void TestSaveWithoutFinishLeavesFinishedUsernameEmpty()
        {
            OpenMatchAndRound();

            persistence.Save(info);

            Assert.That(Persisted().FinishedUsername, Is.Null);
        }

        [Test]
        public void TestSaveWithoutFinishLeavesFinishedTriesZero()
        {
            OpenMatchAndRound();

            persistence.Save(info);

            Assert.That(Persisted().FinishedTries, Is.EqualTo(NoTries));
        }

        [Test]
        public void TestSaveRunningClockStoresDeadline()
        {
            OpenMatchAndRound();
            StartClock();

            persistence.Save(info);

            Assert.That(Persisted().DeadlineUtc, Is.Not.Null);
        }

        [Test]
        public void TestSaveWithoutClockLeavesDeadlineEmpty()
        {
            OpenMatchAndRound();

            persistence.Save(info);

            Assert.That(Persisted().DeadlineUtc, Is.Null);
        }

        [Test]
        public void TestSaveTwiceKeepsSingleRow()
        {
            OpenMatchAndRound();
            persistence.Save(info);

            persistence.Save(info);

            Assert.That(CountPersisted(), Is.EqualTo(SingleRow));
        }

        [Test]
        public void TestSaveTwiceUpdatesPoints()
        {
            OpenMatchAndRound();
            persistence.Save(info);
            MatchCallbackRegistry.ApplyRoundOutcome(room.RoomId, WinnerResult(firstPlayer.username));

            persistence.Save(info);

            Assert.That(Persisted().PlayerOnePoints, Is.EqualTo(PointsWon));
        }

        [Test]
        public void TestDeleteRemovesRow()
        {
            OpenMatchAndRound();
            persistence.Save(info);

            persistence.Delete(room.RoomId);

            Assert.That(CountPersisted(), Is.EqualTo(NoRows));
        }

        [Test]
        public void TestDeleteUnknownRoomDoesNotThrow()
        {
            Assert.DoesNotThrow(() => persistence.Delete(room.RoomId));
        }

        [Test]
        public void TestDeleteTwiceDoesNotThrow()
        {
            OpenMatchAndRound();
            persistence.Save(info);
            persistence.Delete(room.RoomId);

            Assert.DoesNotThrow(() => persistence.Delete(room.RoomId));
        }

        [Test]
        public void TestSaveNullInfoThrowsNullReference()
        {
            OpenMatchAndRound();

            Assert.Throws<NullReferenceException>(() => persistence.Save(null));
        }

        private void OpenMatchAndRound()
        {
            MatchCallbackRegistry.StartMatch(room.RoomId);
            MatchCallbackRegistry.OpenRound(room.RoomId);
        }

        private void StartClock()
        {
            MatchCallbackRegistry.TryStartClock(room.RoomId, firstPlayer.username, OneMinute);
            MatchCallbackRegistry.TryStartClock(room.RoomId, secondPlayer.username, OneMinute);
        }

        private MatchRoundRecord Persisted()
        {
            return new MatchRoundStateRepository().GetAll().SingleOrDefault(record => record.RoomId == room.RoomId);
        }

        private int CountPersisted()
        {
            return new MatchRoundStateRepository().GetAll().Count(record => record.RoomId == room.RoomId);
        }

        private RoundResult WinnerResult(string winner)
        {
            return new RoundResult
            {
                WinnerUsername = winner,
                Players = new[]
                {
                    Progress(firstPlayer.username, TriesFirst, winner == firstPlayer.username),
                    Progress(secondPlayer.username, TriesSecond, winner == secondPlayer.username)
                }
            };
        }

        private static OpponentProgress Progress(string username, int tries, bool solved)
        {
            return new OpponentProgress { Username = username, TriesUsed = tries, Solved = solved };
        }

        private static void ResetRegistry(int roomId)
        {
            MatchRoundScheduler.Cancel(roomId);
            MatchCallbackRegistry.TryCancelMatch(roomId);
            MatchCallbackRegistry.TryAbandonRound(roomId);
        }
    }
}
