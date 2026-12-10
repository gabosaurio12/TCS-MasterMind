using MasterMind_Server.Contracts;
using MasterMind_Server.Repositories;
using MasterMind_Server.Services;
using MasterMind_Server.Services.PlayerHelpers;
using MasterMind_Server.Tests.TestSupport;
using NUnit.Framework;
using System;
using System.Linq;
using PlayerEntity = MasterMind_Server.Data.Player;

namespace MasterMind_Server.Tests
{
    [TestFixture]
    [NonParallelizable]
    public class PlayerExitHandlerTests
    {
        private const string UnknownUsername = "servertest_unknown_user";
        private const string EnigmaDifficulty = "Enigma";

        private static readonly TimeSpan NoCallbackTimeout = TimeSpan.FromMilliseconds(800);

        private PlayerExitHandler handler;
        private PlayerEntity firstPlayer;
        private PlayerEntity secondPlayer;
        private Room room;

        [SetUp]
        public void SetUp()
        {
            TestDatabase.CleanupTestData();
            handler = new PlayerExitHandler();
            firstPlayer = TestDataFactory.CreatePlayer();
            secondPlayer = TestDataFactory.CreatePlayer();
        }

        [TearDown]
        public void TearDown()
        {
            TestDatabase.CleanupTestData();
        }

        [Test]
        public void TestLeaveRoomAloneInRoomDeletesRoom()
        {
            CreateSoloRoom();

            handler.LeaveRoom(firstPlayer.username);

            Assert.That(TestDatabase.DoesRoomExist(room.RoomId), Is.False);
        }

        [Test]
        public void TestLeaveRoomWithCompanionPromotesCompanionToHost()
        {
            CreateReadyRoom();

            handler.LeaveRoom(firstPlayer.username);

            Assert.That(TestDatabase.GetRoomPlayerOneId(room.RoomId), Is.EqualTo(secondPlayer.player_id));
        }

        [Test]
        public void TestLeaveRoomNullUsernameDoesNotThrow()
        {
            Assert.DoesNotThrow(() => handler.LeaveRoom(null));
        }

        [Test]
        public void TestLeaveRoomEmptyUsernameDoesNotThrow()
        {
            Assert.DoesNotThrow(() => handler.LeaveRoom(string.Empty));
        }

        [Test]
        public void TestLeaveRoomUnknownUsernameDoesNotThrow()
        {
            Assert.DoesNotThrow(() => handler.LeaveRoom(UnknownUsername));
        }

        [Test]
        public void TestLeaveRoomPlayerWithoutRoomDoesNotThrow()
        {
            Assert.DoesNotThrow(() => handler.LeaveRoom(firstPlayer.username));
        }

        [Test]
        public void TestLeaveRoomCalledTwiceDoesNotThrow()
        {
            CreateReadyRoom();
            handler.LeaveRoom(firstPlayer.username);

            Assert.DoesNotThrow(() => handler.LeaveRoom(firstPlayer.username));
        }

        [Test]
        public void TestLeaveRoomOpenRoundNotifiesOpponentAbandoned()
        {
            using (var session = new ExitSession(this))
            {
                handler.LeaveRoom(firstPlayer.username);

                Assert.That(session.SecondProbe.WaitForOpponentAbandoned(TestDataFactory.CallbackTimeout), Is.True);
            }
        }

        [Test]
        public void TestLeaveRoomOpenRoundReportsLeavingUsername()
        {
            using (var session = new ExitSession(this))
            {
                handler.LeaveRoom(firstPlayer.username);
                session.SecondProbe.WaitForOpponentAbandoned(TestDataFactory.CallbackTimeout);

                Assert.That(session.SecondProbe.LastAbandonedUsername, Is.EqualTo(firstPlayer.username));
            }
        }

        [Test]
        public void TestLeaveRoomOpenRoundDeletesPersistedRoundState()
        {
            using (new ExitSession(this))
            {
                handler.LeaveRoom(firstPlayer.username);

                Assert.That(CountPersistedRounds(), Is.EqualTo(0));
            }
        }

        [Test]
        public void TestLeaveRoomWithoutOpenRoundDoesNotNotifyAbandoned()
        {
            CreateReadyRoom();
            var probe = new MatchCallbackProbe();
            using (var host = new MatchServiceHost())
            {
                host.Start();
                using (var client = host.CreateClient(probe))
                {
                    client.Service.Subscribe(secondPlayer.username);
                    handler.LeaveRoom(firstPlayer.username);

                    Assert.That(probe.WaitForOpponentAbandoned(NoCallbackTimeout), Is.False);
                }
            }
        }

        [Test]
        public void TestLeaveAfterConnectionLostNotifiesConnectionLost()
        {
            using (var session = new ExitSession(this))
            {
                handler.LeaveAfterConnectionLost(firstPlayer.username);
                WaitUntilConnectionLost(session.SecondProbe);

                Assert.That(session.SecondProbe.LastConnectionLostUsername, Is.EqualTo(firstPlayer.username));
            }
        }

        [Test]
        public void TestLeaveAfterConnectionLostDoesNotNotifyAbandoned()
        {
            using (var session = new ExitSession(this))
            {
                handler.LeaveAfterConnectionLost(firstPlayer.username);

                Assert.That(session.SecondProbe.WaitForOpponentAbandoned(NoCallbackTimeout), Is.False);
            }
        }

        [Test]
        public void TestLeaveAfterConnectionLostSavesNoRecords()
        {
            using (new ExitSession(this))
            {
                handler.LeaveAfterConnectionLost(firstPlayer.username);

                Assert.That(TestDatabase.GetTriesRecords(secondPlayer.player_id), Is.Empty);
            }
        }

        [Test]
        public void TestLeaveAfterConnectionLostPromotesCompanionToHost()
        {
            using (new ExitSession(this))
            {
                handler.LeaveAfterConnectionLost(firstPlayer.username);

                Assert.That(TestDatabase.GetRoomPlayerOneId(room.RoomId), Is.EqualTo(secondPlayer.player_id));
            }
        }

        [Test]
        public void TestLeaveAfterConnectionLostPlayerWithoutRoomDoesNotThrow()
        {
            Assert.DoesNotThrow(() => handler.LeaveAfterConnectionLost(firstPlayer.username));
        }

        [Test]
        public void TestLeaveAfterConnectionLostNullUsernameDoesNotThrow()
        {
            Assert.DoesNotThrow(() => handler.LeaveAfterConnectionLost(null));
        }

        [Test]
        public void TestHandleLostConnectionGuestKeepsGuestOnline()
        {
            var guestName = CreateGuest();

            handler.HandleLostConnection(guestName);
            var guest = TestDatabase.GetPlayerByUsername(guestName);

            Assert.That(guest.is_online, Is.EqualTo(PlayerRepository.OnlineValue));
        }

        [Test]
        public void TestHandleLostConnectionGuestInRoomKeepsRoom()
        {
            var guestName = CreateGuest();
            var newRoom = MatchTestRoom.BuildRoom(guestName, TestDataFactory.DefaultGamemode, EnigmaDifficulty);
            room = new RoomService().CreateRoom(newRoom).Room;

            handler.HandleLostConnection(guestName);

            Assert.That(TestDatabase.DoesRoomExist(room.RoomId), Is.True);
        }

        [Test]
        public void TestHandleLostConnectionRegisteredPlayerGoesOffline()
        {
            TestDatabase.SetOnlineStatus(firstPlayer.player_id, PlayerRepository.OnlineValue);

            handler.HandleLostConnection(firstPlayer.username);

            Assert.That(
                TestDatabase.GetPlayerByUsername(firstPlayer.username).is_online,
                Is.Not.EqualTo(PlayerRepository.OnlineValue));
        }

        [Test]
        public void TestHandleLostConnectionRegisteredPlayerInRoomLeavesRoom()
        {
            CreateSoloRoom();
            TestDatabase.SetOnlineStatus(firstPlayer.player_id, PlayerRepository.OnlineValue);

            handler.HandleLostConnection(firstPlayer.username);

            Assert.That(TestDatabase.DoesRoomExist(room.RoomId), Is.False);
        }

        [Test]
        public void TestHandleLostConnectionOpenRoundNotifiesConnectionLost()
        {
            using (var session = new ExitSession(this))
            {
                handler.HandleLostConnection(firstPlayer.username);
                WaitUntilConnectionLost(session.SecondProbe);

                Assert.That(session.SecondProbe.LastConnectionLostUsername, Is.EqualTo(firstPlayer.username));
            }
        }

        [Test]
        public void TestHandleLostConnectionUnknownUsernameThrowsNullReference()
        {
            Assert.Throws<NullReferenceException>(() => handler.HandleLostConnection(UnknownUsername));
        }

        private static void WaitUntilConnectionLost(MatchCallbackProbe probe)
        {
            var deadline = DateTime.UtcNow + TestDataFactory.CallbackTimeout;
            while (probe.LastConnectionLostUsername == null && DateTime.UtcNow < deadline)
            {
                System.Threading.Thread.Sleep(50);
            }
        }

        private static string CreateGuest()
        {
            string guestName = TestDataFactory.CreateUniqueUsername();
            new PlayerService().CreateGuest(guestName);
            return guestName;
        }

        private int CountPersistedRounds()
        {
            return new MatchRoundStateRepository().GetAll().Count(record => record.RoomId == room.RoomId);
        }

        private void CreateSoloRoom()
        {
            var newRoom = MatchTestRoom.BuildRoom(
                firstPlayer.username, TestDataFactory.DefaultGamemode, EnigmaDifficulty);
            room = new RoomService().CreateRoom(newRoom).Room;
        }

        private void CreateReadyRoom()
        {
            var newRoom = MatchTestRoom.BuildRoom(
                firstPlayer.username, TestDataFactory.DefaultGamemode, EnigmaDifficulty);
            room = MatchTestRoom.CreateReadyRoom(newRoom, secondPlayer.username);
        }

        private sealed class ExitSession : IDisposable
        {
            private readonly MatchServiceHost host = new MatchServiceHost();
            private readonly MatchServiceClient secondClient;

            public ExitSession(PlayerExitHandlerTests owner)
            {
                owner.CreateReadyRoom();
                host.Start();
                SecondProbe = new MatchCallbackProbe();
                secondClient = host.CreateClient(SecondProbe);
                secondClient.Service.Subscribe(owner.secondPlayer.username);
                new MatchService().UpdateCode(owner.firstPlayer.username);
            }

            public MatchCallbackProbe SecondProbe { get; }

            public void Dispose()
            {
                secondClient.Dispose();
                host.Dispose();
            }
        }
    }
}
