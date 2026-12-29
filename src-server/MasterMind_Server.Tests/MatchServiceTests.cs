using MasterMind_Server.Contracts;
using MasterMind_Server.Data;
using MasterMind_Server.Exceptions;
using MasterMind_Server.Repositories.Enums;
using MasterMind_Server.Services;
using MasterMind_Server.Services.MatchHelpers;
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
    public class MatchServiceTests
    {
        private const string UnknownUsername = "servertest_unknown_user";
        private const string EnigmaDifficulty = "Enigma";
        private const int CodeLength = 4;
        private const int LongUsernameLength = 500;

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
            var newRoom = MatchTestRoom.BuildRoom(
                firstPlayer.username, TestDataFactory.DefaultGamemode, EnigmaDifficulty);
            room = MatchTestRoom.CreateReadyRoom(newRoom, secondPlayer.username);
        }

        [TearDown]
        public void TearDown()
        {
            TestDatabase.CleanupTestData();
        }

        [Test]
        public void TestUpdateCodePlayerOneReadyReturnsSuccess()
        {
            string result = matchService.UpdateCode(firstPlayer.username);

            Assert.That(result, Is.EqualTo(RepositoriesMessages.Success.ToString()));
        }

        [Test]
        public void TestUpdateCodePlayerOneReadyActivatesSnapshot()
        {
            matchService.UpdateCode(firstPlayer.username);

            Assert.That(matchService.GetMatchSnapshot(firstPlayer.username).IsActive, Is.True);
        }

        [Test]
        public void TestUpdateCodePlayerOneReadyStoresSecretCode()
        {
            matchService.UpdateCode(firstPlayer.username);

            Assert.That(TestDatabase.GetSecretCode(room.RoomId), Has.Length.EqualTo(CodeLength));
        }

        [Test]
        public void TestUpdateCodePlayerTwoThrowsNotPlayerOne()
        {
            AssertFault(() => matchService.UpdateCode(secondPlayer.username), ErrorMessages.NotPlayerOne);
        }

        [Test]
        public void TestUpdateCodePlayersNotReadyThrowsPlayersNotReady()
        {
            var notReadyPlayer = TestDataFactory.CreatePlayer();
            var notReadyRoom = MatchTestRoom.BuildRoom(
                notReadyPlayer.username, TestDataFactory.DefaultGamemode, EnigmaDifficulty);
            new RoomService().CreateRoom(notReadyRoom);

            AssertFault(() => matchService.UpdateCode(notReadyPlayer.username), ErrorMessages.PlayersNotReady);
        }

        [Test]
        public void TestUpdateCodeUnknownUserThrowsPlayerNotFound()
        {
            AssertFault(() => matchService.UpdateCode(UnknownUsername), ErrorMessages.PlayerNotFound);
        }

        [Test]
        public void TestUpdateCodeNullUsernameThrowsPlayerNotFound()
        {
            AssertFault(() => matchService.UpdateCode(null), ErrorMessages.PlayerNotFound);
        }

        [Test]
        public void TestUpdateCodeEmptyUsernameThrowsPlayerNotFound()
        {
            AssertFault(() => matchService.UpdateCode(string.Empty), ErrorMessages.PlayerNotFound);
        }

        [Test]
        public void TestUpdateCodeVeryLongUsernameThrowsPlayerNotFound()
        {
            string longUsername = new string('a', LongUsernameLength);

            AssertFault(() => matchService.UpdateCode(longUsername), ErrorMessages.PlayerNotFound);
        }

        [Test]
        public void TestUpdateCodePlayerWithoutRoomThrowsPlayerNotInRoom()
        {
            var lonePlayer = TestDataFactory.CreatePlayer();

            AssertFault(() => matchService.UpdateCode(lonePlayer.username), ErrorMessages.PlayerNotInRoom);
        }

        [Test]
        public void TestUpdateCodeCalledTwiceRestartsRoundNumber()
        {
            matchService.UpdateCode(firstPlayer.username);
            PlayRoundWonByFirst();

            matchService.UpdateCode(firstPlayer.username);

            Assert.That(matchService.GetMatchSnapshot(firstPlayer.username).RoundNumber, Is.EqualTo(1));
        }

        [Test]
        public void TestGetMaxTriesEnigmaReturnsDifficultyLimit()
        {
            int maxTries = matchService.GetMaxTries(firstPlayer.username);

            Assert.That(maxTries, Is.EqualTo(TriesRules.GetMaxTries(EnigmaDifficulty)));
        }

        [Test]
        public void TestGetMaxTriesSecondPlayerReturnsSameLimit()
        {
            int maxTries = matchService.GetMaxTries(secondPlayer.username);

            Assert.That(maxTries, Is.EqualTo(TriesRules.GetMaxTries(EnigmaDifficulty)));
        }

        [Test]
        public void TestGetMaxTriesUnknownUserThrowsPlayerNotFound()
        {
            AssertFault(() => matchService.GetMaxTries(UnknownUsername), ErrorMessages.PlayerNotFound);
        }

        [Test]
        public void TestGetMaxTriesNullUsernameThrowsPlayerNotFound()
        {
            AssertFault(() => matchService.GetMaxTries(null), ErrorMessages.PlayerNotFound);
        }

        [Test]
        public void TestGetMaxTriesPlayerWithoutRoomThrowsPlayerNotInRoom()
        {
            var lonePlayer = TestDataFactory.CreatePlayer();

            AssertFault(() => matchService.GetMaxTries(lonePlayer.username), ErrorMessages.PlayerNotInRoom);
        }

        [Test]
        public void TestValidateTryThreeColoursThrowsInvalidCode()
        {
            var codeTry = new CodeTry { Code = new[] { "Blue", "Red", "Green" } };

            AssertFault(() => matchService.ValidateTry(firstPlayer.username, codeTry), ErrorMessages.InvalidCode);
        }

        [Test]
        public void TestValidateTryFiveColoursThrowsInvalidCode()
        {
            var codeTry = new CodeTry { Code = new[] { "Blue", "Red", "Green", "Blue", "Red" } };

            AssertFault(() => matchService.ValidateTry(firstPlayer.username, codeTry), ErrorMessages.InvalidCode);
        }

        [Test]
        public void TestValidateTryEmptyCodeThrowsInvalidCode()
        {
            var codeTry = new CodeTry { Code = new string[0] };

            AssertFault(() => matchService.ValidateTry(firstPlayer.username, codeTry), ErrorMessages.InvalidCode);
        }

        [Test]
        public void TestValidateTryNullColourThrowsInvalidCode()
        {
            var codeTry = new CodeTry { Code = new[] { "Blue", null, "Green", "Red" } };

            AssertFault(() => matchService.ValidateTry(firstPlayer.username, codeTry), ErrorMessages.InvalidCode);
        }

        [Test]
        public void TestValidateTryEmptyColourThrowsInvalidCode()
        {
            var codeTry = new CodeTry { Code = new[] { "Blue", string.Empty, "Green", "Red" } };

            AssertFault(() => matchService.ValidateTry(firstPlayer.username, codeTry), ErrorMessages.InvalidCode);
        }

        [Test]
        public void TestValidateTryNumericColourThrowsInvalidCode()
        {
            var codeTry = new CodeTry { Code = new[] { "Blue", "0", "Green", "Red" } };

            AssertFault(() => matchService.ValidateTry(firstPlayer.username, codeTry), ErrorMessages.InvalidCode);
        }

        [Test]
        public void TestValidateTryBeforeUpdateCodeThrowsSecretCodeNotFound()
        {
            AssertFault(() => matchService.ValidateTry(firstPlayer.username, BuildAnyValidTry()),
                ErrorMessages.SecretCodeNotFound);
        }

        [Test]
        public void TestValidateTryUnknownUserThrowsPlayerNotFound()
        {
            AssertFault(() => matchService.ValidateTry(UnknownUsername, BuildAnyValidTry()),
                ErrorMessages.PlayerNotFound);
        }

        [Test]
        public void TestValidateTryCorrectCodeReturnsIsCorrect()
        {
            matchService.UpdateCode(firstPlayer.username);

            var clues = matchService.ValidateTry(firstPlayer.username, MatchTestRoom.BuildCorrectTry(room.RoomId));

            Assert.That(clues.IsCorrect, Is.True);
        }

        [Test]
        public void TestValidateTryCorrectCodeReturnsAllBlackClues()
        {
            matchService.UpdateCode(firstPlayer.username);

            var clues = matchService.ValidateTry(firstPlayer.username, MatchTestRoom.BuildCorrectTry(room.RoomId));

            Assert.That(clues.CluesResult.All(clue => clue == ClueType.Black.ToString()), Is.True);
        }

        [Test]
        public void TestValidateTryWrongCodeReturnsNotCorrect()
        {
            matchService.UpdateCode(firstPlayer.username);

            var clues = matchService.ValidateTry(firstPlayer.username, MatchTestRoom.BuildWrongTry(room.RoomId));

            Assert.That(clues.IsCorrect, Is.False);
        }

        [Test]
        public void TestValidateTryWrongCodeReturnsOneClueByPosition()
        {
            matchService.UpdateCode(firstPlayer.username);

            var clues = matchService.ValidateTry(firstPlayer.username, MatchTestRoom.BuildWrongTry(room.RoomId));

            Assert.That(clues.CluesResult, Has.Length.EqualTo(CodeLength));
        }

        [Test]
        public void TestValidateTryLastAllowedTryDoesNotThrow()
        {
            matchService.UpdateCode(firstPlayer.username);
            int maxTries = matchService.GetMaxTries(firstPlayer.username);
            SpendWrongTries(maxTries - 1);

            Assert.DoesNotThrow(() => matchService.ValidateTry(
                firstPlayer.username, MatchTestRoom.BuildWrongTry(room.RoomId)));
        }

        [Test]
        public void TestValidateTryBeyondMaxTriesThrowsTriesExhausted()
        {
            matchService.UpdateCode(firstPlayer.username);
            SpendWrongTries(matchService.GetMaxTries(firstPlayer.username));

            AssertFault(() => matchService.ValidateTry(
                firstPlayer.username, MatchTestRoom.BuildWrongTry(room.RoomId)), ErrorMessages.TriesExhausted);
        }

        [Test]
        public void TestValidateTryInvalidCodeDoesNotConsumeTry()
        {
            matchService.UpdateCode(firstPlayer.username);
            int maxTries = matchService.GetMaxTries(firstPlayer.username);
            bool invalidCodesRejected = true;
            for (int attempt = 0; attempt < maxTries; attempt++)
            {
                try
                {
                    matchService.ValidateTry(
                        firstPlayer.username,
                        new CodeTry { Code = new[] { "Blue" } });
                    invalidCodesRejected = false;
                }
                catch (FaultException<ErrorMessage> fault)
                {
                    invalidCodesRejected &= fault.Detail.Message == ErrorMessages.InvalidCode.ToString();
                }
            }

            var result = matchService.ValidateTry(
                firstPlayer.username, MatchTestRoom.BuildWrongTry(room.RoomId));

            Assert.That(invalidCodesRejected && !result.IsCorrect, Is.True);
        }

        [Test]
        public void TestValidateTrySameCorrectCodeTwiceDoesNotThrow()
        {
            matchService.UpdateCode(firstPlayer.username);
            matchService.ValidateTry(firstPlayer.username, MatchTestRoom.BuildCorrectTry(room.RoomId));

            Assert.DoesNotThrow(() => matchService.ValidateTry(
                firstPlayer.username, MatchTestRoom.BuildCorrectTry(room.RoomId)));
        }

        [Test]
        public void TestReadyForRoundTriesModeDoesNotThrow()
        {
            Assert.DoesNotThrow(() => matchService.ReadyForRound(firstPlayer.username));
        }

        [Test]
        public void TestReadyForRoundTriesModeTwiceDoesNotStartClock()
        {
            matchService.UpdateCode(firstPlayer.username);
            matchService.ReadyForRound(firstPlayer.username);
            matchService.ReadyForRound(firstPlayer.username);

            Assert.That(matchService.GetMatchSnapshot(firstPlayer.username).IsClockRunning, Is.False);
        }

        [Test]
        public void TestReadyForRoundUnknownUserThrowsPlayerNotFound()
        {
            AssertFault(() => matchService.ReadyForRound(UnknownUsername), ErrorMessages.PlayerNotFound);
        }

        [Test]
        public void TestReadyForRoundPlayerWithoutRoomThrowsPlayerNotInRoom()
        {
            var lonePlayer = TestDataFactory.CreatePlayer();

            AssertFault(() => matchService.ReadyForRound(lonePlayer.username), ErrorMessages.PlayerNotInRoom);
        }

        [Test]
        public void TestGetMatchSnapshotActiveRoundReportsFirstRound()
        {
            matchService.UpdateCode(firstPlayer.username);

            Assert.That(matchService.GetMatchSnapshot(firstPlayer.username).RoundNumber, Is.EqualTo(1));
        }

        [Test]
        public void TestGetMatchSnapshotActiveRoundReportsZeroScores()
        {
            matchService.UpdateCode(firstPlayer.username);

            var snapshot = matchService.GetMatchSnapshot(secondPlayer.username);

            Assert.That(snapshot.Scores.All(score => score.Points == 0), Is.True);
        }

        [Test]
        public void TestGetMatchSnapshotActiveRoundListsBothPlayers()
        {
            matchService.UpdateCode(firstPlayer.username);

            Assert.That(matchService.GetMatchSnapshot(firstPlayer.username).Scores, Has.Length.EqualTo(2));
        }

        [Test]
        public void TestGetMatchSnapshotBeforeUpdateCodeIsInactive()
        {
            Assert.That(matchService.GetMatchSnapshot(firstPlayer.username).IsActive, Is.False);
        }

        [Test]
        public void TestGetMatchSnapshotUnknownUserIsInactive()
        {
            Assert.That(matchService.GetMatchSnapshot(UnknownUsername).IsActive, Is.False);
        }

        [Test]
        public void TestGetMatchSnapshotUnknownUserReturnsEmptyScores()
        {
            Assert.That(matchService.GetMatchSnapshot(UnknownUsername).Scores, Is.Empty);
        }

        [Test]
        public void TestGetMatchSnapshotNullUsernameReturnsEmptyScores()
        {
            Assert.That(matchService.GetMatchSnapshot(null).Scores, Is.Empty);
        }

        [Test]
        public void TestSubscribeWithoutOperationContextDoesNotThrow()
        {
            Assert.DoesNotThrow(() => matchService.Subscribe(firstPlayer.username));
        }

        [Test]
        public void TestSubscribeNullUsernameDoesNotThrow()
        {
            Assert.DoesNotThrow(() => matchService.Subscribe(null));
        }

        [Test]
        public void TestUnsubscribeWithoutOperationContextDoesNotThrow()
        {
            Assert.DoesNotThrow(() => matchService.Unsubscribe(firstPlayer.username));
        }

        [Test]
        public void TestUnsubscribeNullUsernameDoesNotThrow()
        {
            Assert.DoesNotThrow(() => matchService.Unsubscribe(null));
        }

        [Test]
        public void TestSubscribeTwiceKeepsReceivingRoundResolved()
        {
            using (var host = new MatchServiceHost())
            {
                host.Start();
                var probe = new MatchCallbackProbe();
                using (var client = host.CreateClient(probe))
                {
                    client.Service.Subscribe(firstPlayer.username);
                    client.Service.Subscribe(firstPlayer.username);
                    matchService.UpdateCode(firstPlayer.username);
                    PlayRoundWonBySecond();

                    Assert.That(probe.WaitForRoundResolved(TestDataFactory.CallbackTimeout), Is.True);
                }
            }
        }

        private static void AssertFault(Action action, ErrorMessages expected)
        {
            Assert.That(
                action,
                Throws.TypeOf<FaultException<ErrorMessage>>()
                    .With.Property("Detail").Property("Message").EqualTo(expected.ToString()));
        }

        private static CodeTry BuildAnyValidTry()
        {
            return new CodeTry { Code = Enumerable.Repeat(Colours.Blue.ToString(), CodeLength).ToArray() };
        }

        private void SpendWrongTries(int count)
        {
            for (int attempt = 0; attempt < count; attempt++)
            {
                matchService.ValidateTry(firstPlayer.username, MatchTestRoom.BuildWrongTry(room.RoomId));
            }
        }

        private void PlayRoundWonByFirst()
        {
            matchService.ValidateTry(firstPlayer.username, MatchTestRoom.BuildCorrectTry(room.RoomId));
            matchService.ValidateTry(secondPlayer.username, MatchTestRoom.BuildWrongTry(room.RoomId));
            matchService.ValidateTry(secondPlayer.username, MatchTestRoom.BuildCorrectTry(room.RoomId));
        }

        private void PlayRoundWonBySecond()
        {
            matchService.ValidateTry(secondPlayer.username, MatchTestRoom.BuildCorrectTry(room.RoomId));
            matchService.ValidateTry(firstPlayer.username, MatchTestRoom.BuildWrongTry(room.RoomId));
            matchService.ValidateTry(firstPlayer.username, MatchTestRoom.BuildCorrectTry(room.RoomId));
        }
    }
}
