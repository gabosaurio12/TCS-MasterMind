using MasterMind_Server.Contracts;
using MasterMind_Server.Data;
using MasterMind_Server.Exceptions;
using MasterMind_Server.Repositories;
using MasterMind_Server.Repositories.ClassHelpers;
using MasterMind_Server.Repositories.Enums;
using MasterMind_Server.Services;
using MasterMind_Server.Tests.TestSupport;
using NUnit.Framework;
using System;
using System.Linq;
using System.ServiceModel;
using PlayerEntity = MasterMind_Server.Data.Player;

namespace MasterMind_Server.Tests
{
    [TestFixture]
    [NonParallelizable]
    public class MatchTriesTests
    {
        private const string EasyDifficulty = "Easy";
        private const string NormalDifficulty = "Normal";
        private const string HardDifficulty = "Hard";
        private const string EnigmaDifficulty = "Enigma";
        private const string UnknownUsername = "servertest_unknown_user";
        private const int CodeLength = 4;
        private const int EasyMaxTries = 10;
        private const int NormalMaxTries = 8;
        private const int HardMaxTries = 5;
        private const int EnigmaMaxTries = 3;

        private MatchService matchService;
        private PlayerEntity firstPlayer;
        private PlayerEntity secondPlayer;
        private Room room;

        [SetUp]
        public void SetUp()
        {
            TestDatabase.CleanupTestData();
            matchService = new MatchService();
            firstPlayer = TestDataFactory.CreatePlayer();
            secondPlayer = TestDataFactory.CreatePlayer();
        }

        [TearDown]
        public void TearDown()
        {
            TestDatabase.CleanupTestData();
        }

        [Test]
        public void TestValidateTryCorrectCodeFirstTryReturnsIsCorrect()
        {
            StartMatch(EnigmaDifficulty);

            Assert.That(matchService.ValidateTry(firstPlayer.username, CorrectTry()).IsCorrect, Is.True);
        }

        [Test]
        public void TestValidateTryCorrectCodeFirstTryReturnsOnlyBlackClues()
        {
            StartMatch(EnigmaDifficulty);

            var clues = matchService.ValidateTry(firstPlayer.username, CorrectTry()).CluesResult;

            Assert.That(clues, Is.All.EqualTo("Black"));
        }

        [Test]
        public void TestGetMaxTriesEasyReturnsTen()
        {
            StartMatch(EasyDifficulty);

            Assert.That(matchService.GetMaxTries(firstPlayer.username), Is.EqualTo(EasyMaxTries));
        }

        [Test]
        public void TestGetMaxTriesNormalReturnsEight()
        {
            StartMatch(NormalDifficulty);

            Assert.That(matchService.GetMaxTries(firstPlayer.username), Is.EqualTo(NormalMaxTries));
        }

        [Test]
        public void TestGetMaxTriesHardReturnsFive()
        {
            StartMatch(HardDifficulty);

            Assert.That(matchService.GetMaxTries(firstPlayer.username), Is.EqualTo(HardMaxTries));
        }

        [Test]
        public void TestValidateTryEasyLastAllowedTryDoesNotThrow()
        {
            StartMatch(EasyDifficulty);
            SpendWrongTries(firstPlayer.username, EasyMaxTries - 1);

            Assert.DoesNotThrow(() => matchService.ValidateTry(firstPlayer.username, WrongTry()));
        }

        [Test]
        public void TestValidateTryEasyBeyondMaxTriesThrowsTriesExhausted()
        {
            StartMatch(EasyDifficulty);
            SpendWrongTries(firstPlayer.username, EasyMaxTries);

            AssertFault(() => matchService.ValidateTry(firstPlayer.username, WrongTry()),
                ErrorMessages.TriesExhausted);
        }

        [Test]
        public void TestValidateTryNormalLastAllowedTryDoesNotThrow()
        {
            StartMatch(NormalDifficulty);
            SpendWrongTries(firstPlayer.username, NormalMaxTries - 1);

            Assert.DoesNotThrow(() => matchService.ValidateTry(firstPlayer.username, WrongTry()));
        }

        [Test]
        public void TestValidateTryNormalBeyondMaxTriesThrowsTriesExhausted()
        {
            StartMatch(NormalDifficulty);
            SpendWrongTries(firstPlayer.username, NormalMaxTries);

            AssertFault(() => matchService.ValidateTry(firstPlayer.username, WrongTry()),
                ErrorMessages.TriesExhausted);
        }

        [Test]
        public void TestValidateTryHardLastAllowedTryDoesNotThrow()
        {
            StartMatch(HardDifficulty);
            SpendWrongTries(firstPlayer.username, HardMaxTries - 1);

            Assert.DoesNotThrow(() => matchService.ValidateTry(firstPlayer.username, WrongTry()));
        }

        [Test]
        public void TestValidateTryHardBeyondMaxTriesThrowsTriesExhausted()
        {
            StartMatch(HardDifficulty);
            SpendWrongTries(firstPlayer.username, HardMaxTries);

            AssertFault(() => matchService.ValidateTry(firstPlayer.username, WrongTry()),
                ErrorMessages.TriesExhausted);
        }

        [Test]
        public void TestValidateTryCorrectOnLastAllowedTryReturnsIsCorrect()
        {
            StartMatch(HardDifficulty);
            SpendWrongTries(firstPlayer.username, HardMaxTries - 1);

            Assert.That(matchService.ValidateTry(firstPlayer.username, CorrectTry()).IsCorrect, Is.True);
        }

        [Test]
        public void TestValidateTryNullCodeTryThrowsInvalidCode()
        {
            StartMatch(EnigmaDifficulty);

            AssertFault(() => matchService.ValidateTry(firstPlayer.username, null), ErrorMessages.InvalidCode);
        }

        [Test]
        public void TestValidateTryNullCodeArrayThrowsInvalidCode()
        {
            StartMatch(EnigmaDifficulty);

            AssertFault(() => matchService.ValidateTry(firstPlayer.username, new CodeTry { Code = null }),
                ErrorMessages.InvalidCode);
        }

        [Test]
        public void TestValidateTryLowercaseColourThrowsInvalidCode()
        {
            StartMatch(EnigmaDifficulty);
            var codeTry = new CodeTry { Code = new[] { "blue", "blue", "blue", "blue" } };

            AssertFault(() => matchService.ValidateTry(firstPlayer.username, codeTry), ErrorMessages.InvalidCode);
        }

        [Test]
        public void TestValidateTryColourWithSpacesThrowsInvalidCode()
        {
            StartMatch(EnigmaDifficulty);
            var codeTry = new CodeTry { Code = new[] { " Blue", "Blue", "Blue", "Blue" } };

            AssertFault(() => matchService.ValidateTry(firstPlayer.username, codeTry), ErrorMessages.InvalidCode);
        }

        [Test]
        public void TestValidateTryRepeatedColoursAreAccepted()
        {
            StartMatch(EnigmaDifficulty);
            var codeTry = new CodeTry { Code = Enumerable.Repeat(Colours.Red.ToString(), CodeLength).ToArray() };

            Assert.DoesNotThrow(() => matchService.ValidateTry(firstPlayer.username, codeTry));
        }

        [Test]
        public void TestValidateTrySameWrongTryRepeatedConsumesEveryTry()
        {
            StartMatch(EnigmaDifficulty);
            var repeated = WrongTry();
            for (int attempt = 0; attempt < EnigmaMaxTries; attempt++)
            {
                matchService.ValidateTry(firstPlayer.username, repeated);
            }

            AssertFault(() => matchService.ValidateTry(firstPlayer.username, repeated),
                ErrorMessages.TriesExhausted);
        }

        [Test]
        public void TestValidateTryWrongTryRightAfterUpdateCodeDoesNotThrowRoundNotStarted()
        {
            StartMatch(EnigmaDifficulty);

            Assert.DoesNotThrow(() => matchService.ValidateTry(firstPlayer.username, WrongTry()));
        }

        [Test]
        public void TestValidateTryTriesAreCountedPerPlayerNotPerRoom()
        {
            StartMatch(EnigmaDifficulty);
            SpendWrongTries(firstPlayer.username, EnigmaMaxTries);

            Assert.DoesNotThrow(() => matchService.ValidateTry(secondPlayer.username, WrongTry()));
        }

        [Test]
        public void TestValidateTryUnknownUserThrowsPlayerNotFound()
        {
            StartMatch(EnigmaDifficulty);

            AssertFault(() => matchService.ValidateTry(UnknownUsername, CorrectTry()),
                ErrorMessages.PlayerNotFound);
        }

        [Test]
        public void TestValidateTryPlayerWithoutRoomThrowsPlayerNotInRoom()
        {
            StartMatch(EnigmaDifficulty);
            var loner = TestDataFactory.CreatePlayer();

            AssertFault(() => matchService.ValidateTry(loner.username, CorrectTry()),
                ErrorMessages.PlayerNotInRoom);
        }

        [Test]
        public void TestReadyForRoundTriesModeDoesNotPersistDeadline()
        {
            StartMatch(EnigmaDifficulty);
            matchService.ReadyForRound(firstPlayer.username);
            matchService.ReadyForRound(secondPlayer.username);

            Assert.That(GetPersistedRecord()?.DeadlineUtc, Is.Null);
        }

        [Test]
        public void TestGetMatchSnapshotTriesModeClockIsNotRunning()
        {
            StartMatch(EnigmaDifficulty);

            Assert.That(matchService.GetMatchSnapshot(firstPlayer.username).IsClockRunning, Is.False);
        }

        [Test]
        public void TestValidateTryMixedTryReturnsBlackThenNoneClues()
        {
            StartMatch(EnigmaDifficulty);

            var clues = matchService.ValidateTry(firstPlayer.username, MixedTry()).CluesResult;

            Assert.That(clues, Is.EqualTo(new[] { "Black", "None", "None", "None" }));
        }

        [Test]
        public void TestValidateTryWrongTryReturnsNotCorrect()
        {
            StartMatch(EnigmaDifficulty);

            Assert.That(matchService.ValidateTry(firstPlayer.username, WrongTry()).IsCorrect, Is.False);
        }

        [Test]
        public void TestValidateTryWrongTryReturnsFourClues()
        {
            StartMatch(EnigmaDifficulty);

            Assert.That(matchService.ValidateTry(firstPlayer.username, WrongTry()).CluesResult.Length,
                Is.EqualTo(CodeLength));
        }

        [Test]
        public void TestValidateTryExhaustingTriesNotifiesOpponentUnsolved()
        {
            using (var session = new CallbackSession(this))
            {
                ExhaustTries(session.FirstClient, firstPlayer.username);
                session.SecondProbe.WaitForOpponentFinished(TestDataFactory.CallbackTimeout);

                Assert.That(session.SecondProbe.LastProgress.Solved, Is.False);
            }
        }

        [Test]
        public void TestValidateTryExhaustingTriesReportsMaxTriesUsed()
        {
            using (var session = new CallbackSession(this))
            {
                ExhaustTries(session.FirstClient, firstPlayer.username);
                session.SecondProbe.WaitForOpponentFinished(TestDataFactory.CallbackTimeout);

                Assert.That(session.SecondProbe.LastProgress.TriesUsed, Is.EqualTo(EnigmaMaxTries));
            }
        }

        private void StartMatch(string difficulty)
        {
            var newRoom = MatchTestRoom.BuildRoom(
                firstPlayer.username, TestDataFactory.DefaultGamemode, difficulty);
            room = MatchTestRoom.CreateReadyRoom(newRoom, secondPlayer.username);
            matchService.UpdateCode(firstPlayer.username);
        }

        private void ExhaustTries(MatchServiceClient client, string username)
        {
            for (int attempt = 0; attempt < EnigmaMaxTries; attempt++)
            {
                client.Service.ValidateTry(username, WrongTry());
            }
        }

        private void SpendWrongTries(string username, int count)
        {
            for (int attempt = 0; attempt < count; attempt++)
            {
                matchService.ValidateTry(username, WrongTry());
            }
        }

        private CodeTry CorrectTry()
        {
            return MatchTestRoom.BuildCorrectTry(room.RoomId);
        }

        private CodeTry WrongTry()
        {
            return MatchTestRoom.BuildWrongTry(room.RoomId);
        }

        private CodeTry MixedTry()
        {
            var secret = TestDatabase.GetSecretCode(room.RoomId);
            string absent = Enum.GetNames(typeof(Colours)).First(colour => !secret.Contains(colour));
            return new CodeTry { Code = new[] { secret[0], absent, absent, absent } };
        }

        private MatchRoundRecord GetPersistedRecord()
        {
            return new MatchRoundStateRepository().GetAll().SingleOrDefault(record => record.RoomId == room.RoomId);
        }

        private static void AssertFault(Action action, ErrorMessages expected)
        {
            Assert.That(
                action,
                Throws.TypeOf<FaultException<ErrorMessage>>()
                    .With.Property("Detail").Property("Message").EqualTo(expected.ToString()));
        }

        private sealed class CallbackSession : IDisposable
        {
            private readonly MatchServiceHost host = new MatchServiceHost();

            public CallbackSession(MatchTriesTests owner)
            {
                owner.StartMatch(EnigmaDifficulty);
                host.Start();
                FirstProbe = new MatchCallbackProbe();
                SecondProbe = new MatchCallbackProbe();
                FirstClient = host.CreateClient(FirstProbe);
                SecondClient = host.CreateClient(SecondProbe);
                FirstClient.Service.Subscribe(owner.firstPlayer.username);
                SecondClient.Service.Subscribe(owner.secondPlayer.username);
            }

            public MatchCallbackProbe FirstProbe { get; }

            public MatchCallbackProbe SecondProbe { get; }

            public MatchServiceClient FirstClient { get; }

            public MatchServiceClient SecondClient { get; }

            public void Dispose()
            {
                FirstClient.Dispose();
                SecondClient.Dispose();
                host.Dispose();
            }
        }
    }
}
