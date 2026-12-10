using MasterMind_Server.Contracts;
using MasterMind_Server.Repositories;
using MasterMind_Server.Repositories.ClassHelpers;
using MasterMind_Server.Services;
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
    public class MatchRestorerTests
    {
        private const string HardDifficulty = "Hard";
        private const string EnigmaDifficulty = "Enigma";
        private const int RestoredRoundNumber = 3;
        private const int RestoredPlayerOnePoints = 1;
        private const int RestoredPlayerTwoPoints = 0;

        private static readonly TimeSpan OneMinute = TimeSpan.FromMinutes(1);
        private static readonly TimeSpan SettleWindow = TimeSpan.FromMilliseconds(300);

        private MatchRestorer restorer;
        private PlayerEntity firstPlayer;
        private PlayerEntity secondPlayer;
        private Room room;
        private MatchCallbackProbe firstProbe;
        private MatchCallbackProbe secondProbe;

        [SetUp]
        public void SetUp()
        {
            TestDatabase.CleanupTestData();
            restorer = new MatchRestorer();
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

            MatchCallbackRegistry.Remove(firstPlayer.username);
            MatchCallbackRegistry.Remove(secondPlayer.username);
            TestDatabase.CleanupTestData();
        }

        [Test]
        public void TestRestoreAllWithoutRecordsDoesNotThrow()
        {
            Assert.DoesNotThrow(() => restorer.RestoreAll());
        }

        [Test]
        public void TestRestoreAllSoloRoomRemovesRecord()
        {
            CreateSoloRoom();
            SaveRecord(BuildRecord(OneMinute));

            restorer.RestoreAll();

            Assert.That(Persisted(), Is.Null);
        }

        [Test]
        public void TestRestoreAllSoloRoomDoesNotRegisterRound()
        {
            CreateSoloRoom();
            SaveRecord(BuildRecord(OneMinute));

            restorer.RestoreAll();

            Assert.That(MatchCallbackRegistry.GetRound(room.RoomId), Is.Null);
        }

        [Test]
        public void TestRestoreAllTriesRecordRemovesRecord()
        {
            CreateTriesRoom();
            SaveRecord(BuildRecord(OneMinute));

            restorer.RestoreAll();

            Assert.That(Persisted(), Is.Null);
        }

        [Test]
        public void TestRestoreAllTriesRecordDoesNotRegisterMatch()
        {
            CreateTriesRoom();
            SaveRecord(BuildRecord(OneMinute));

            restorer.RestoreAll();

            Assert.That(MatchCallbackRegistry.GetMatch(room.RoomId), Is.Null);
        }

        [Test]
        public void TestRestoreAllTriesRecordEmptiesRoom()
        {
            CreateTriesRoom();
            SaveRecord(BuildRecord(OneMinute));

            restorer.RestoreAll();

            Assert.That(TestDatabase.DoesRoomExist(room.RoomId), Is.False);
        }

        [Test]
        public void TestRestoreAllTimeTrialRecordRegistersRound()
        {
            CreateTimeTrialRoom();
            SaveRecord(BuildRecord(OneMinute));

            restorer.RestoreAll();

            Assert.That(MatchCallbackRegistry.GetRound(room.RoomId), Is.Not.Null);
        }

        [Test]
        public void TestRestoreAllTimeTrialRecordRestoresRunningClock()
        {
            CreateTimeTrialRoom();
            SaveRecord(BuildRecord(OneMinute));

            restorer.RestoreAll();

            Assert.That(MatchCallbackRegistry.IsClockRunning(room.RoomId), Is.True);
        }

        [Test]
        public void TestRestoreAllTimeTrialRecordRestoresPlayerOnePoints()
        {
            CreateTimeTrialRoom();
            SaveRecord(BuildRecord(OneMinute));

            restorer.RestoreAll();

            Assert.That(
                MatchCallbackRegistry.GetMatch(room.RoomId).GetPoints(firstPlayer.username),
                Is.EqualTo(RestoredPlayerOnePoints));
        }

        [Test]
        public void TestRestoreAllTimeTrialRecordRestoresRoundNumber()
        {
            CreateTimeTrialRoom();
            SaveRecord(BuildRecord(OneMinute));

            restorer.RestoreAll();

            Assert.That(MatchCallbackRegistry.GetMatch(room.RoomId).RoundNumber, Is.EqualTo(RestoredRoundNumber));
        }

        [Test]
        public void TestRestoreAllTimeTrialRecordWithoutDeadlineLeavesClockStopped()
        {
            CreateTimeTrialRoom();
            SaveRecord(BuildRecord(null));

            restorer.RestoreAll();

            Assert.That(MatchCallbackRegistry.IsClockRunning(room.RoomId), Is.False);
        }

        [Test]
        public void TestRestoreAllTimeTrialRecordWithoutDeadlineRegistersRound()
        {
            CreateTimeTrialRoom();
            SaveRecord(BuildRecord(null));

            restorer.RestoreAll();

            Assert.That(MatchCallbackRegistry.GetRound(room.RoomId), Is.Not.Null);
        }

        [Test]
        public void TestRestoreAllTimeTrialExpiredDeadlineNotifiesRoundResolved()
        {
            CreateTimeTrialRoom();
            SaveRecord(BuildRecord(OneMinute.Negate()));

            restorer.RestoreAll();

            Assert.That(firstProbe.WaitForRoundResolved(TestDataFactory.CallbackTimeout), Is.True);
        }

        [Test]
        public void TestRestoreAllTimeTrialFutureDeadlineKeepsRoundUnresolved()
        {
            CreateTimeTrialRoom();
            SaveRecord(BuildRecord(OneMinute));

            restorer.RestoreAll();

            Assert.That(firstProbe.WaitForRoundResolved(SettleWindow), Is.False);
        }

        private void CreateSoloRoom()
        {
            var newRoom = MatchTestRoom.BuildRoom(
                firstPlayer.username, TestDataFactory.DefaultGamemode, HardDifficulty);
            room = new RoomService().CreateRoom(newRoom).Room;
        }

        private void CreateTriesRoom()
        {
            CreateReadyRoom(TestDataFactory.DefaultGamemode, HardDifficulty);
        }

        private void CreateTimeTrialRoom()
        {
            CreateReadyRoom(TimeTrialRules.TimeTrialGameMode, EnigmaDifficulty);
        }

        private void CreateReadyRoom(string gamemode, string difficulty)
        {
            var newRoom = MatchTestRoom.BuildRoom(firstPlayer.username, gamemode, difficulty);
            room = MatchTestRoom.CreateReadyRoom(newRoom, secondPlayer.username);
        }

        private MatchRoundRecord BuildRecord(TimeSpan? deadlineOffset)
        {
            DateTime? deadline = deadlineOffset.HasValue
                ? DateTime.UtcNow.Add(deadlineOffset.Value)
                : (DateTime?)null;
            return new MatchRoundRecord
            {
                RoomId = room.RoomId,
                RoundNumber = RestoredRoundNumber,
                PlayerOnePoints = RestoredPlayerOnePoints,
                PlayerTwoPoints = RestoredPlayerTwoPoints,
                StartedAtUtc = DateTime.UtcNow,
                DeadlineUtc = deadline
            };
        }

        private void SaveRecord(MatchRoundRecord record)
        {
            new MatchRoundStateRepository().Save(record);
        }

        private MatchRoundRecord Persisted()
        {
            return new MatchRoundStateRepository().GetAll().SingleOrDefault(record => record.RoomId == room.RoomId);
        }

        private static void ResetRegistry(int roomId)
        {
            MatchRoundScheduler.Cancel(roomId);
            MatchCallbackRegistry.TryCancelMatch(roomId);
            MatchCallbackRegistry.TryAbandonRound(roomId);
        }
    }
}
