using MasterMind_Server.Contracts;
using MasterMind_Server.Exceptions;
using MasterMind_Server.Repositories.Enums;
using MasterMind_Server.Services;
using MasterMind_Server.Tests.TestSupport;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.ServiceModel;
using PlayerEntity = MasterMind_Server.Data.Player;

namespace MasterMind_Server.Tests
{
    [TestFixture]
    [NonParallelizable]
    public class RoomServiceTests
    {
        private const int MaxReports = 5;
        private const int InvalidRoomId = 0;
        private const int NegativeRoomId = -1;
        private const string MalformedRoomCode = "12A";
        private const string UnknownRoomCode = "000000";
        private const string SixDigitsPattern = "^[0-9]{6}$";
        private const string WrongCodeValue = "000001";
        private const int MaxRoomNameLength = 100;
        private const int RoomCodeLength = 6;
        private const int TwoRooms = 2;
        private RoomService roomService;
        private PlayerEntity roomOwner;

        [SetUp]
        public void SetUp()
        {
            TestDatabase.CleanupTestData();
            roomService = new RoomService();
            roomOwner = TestDataFactory.CreatePlayer();
        }

        [TearDown]
        public void TearDown()
        {
            TestDatabase.CleanupTestData();
        }

        [Test]
        public void TestCreateRoomSuccess()
        {
            Room room = BuildRoom(roomOwner, TestDataFactory.PublicPrivacy);

            RoomCreationResult result = roomService.CreateRoom(room);

            Assert.That(result.Status, Is.EqualTo(RoomResult.Success.ToString()));
        }

        [Test]
        public void TestCreatePrivateRoomReturnsCode()
        {
            Room room = BuildRoom(roomOwner, TestDataFactory.PrivatePrivacy);

            RoomCreationResult result = roomService.CreateRoom(room);

            Assert.That(result.Room.RoomCode, Is.Not.Empty);
        }

        [Test]
        public void TestCreateRoomDuplicateNameReturnsRoomNameTaken()
        {
            Room firstRoom = BuildRoom(roomOwner, TestDataFactory.PublicPrivacy);
            roomService.CreateRoom(firstRoom);
            Room duplicateRoom = BuildRoom(roomOwner, TestDataFactory.PublicPrivacy);
            duplicateRoom.Name = firstRoom.Name;

            RoomCreationResult result = roomService.CreateRoom(duplicateRoom);

            Assert.That(result.Status, Is.EqualTo(RoomResult.RoomNameTaken.ToString()));
        }

        [Test]
        public void TestCreateRoomInvalidGamemodeReturnsError()
        {
            Room room = BuildRoom(roomOwner, TestDataFactory.PublicPrivacy);
            room.Gamemode = "UnknownGamemode";

            RoomCreationResult result = roomService.CreateRoom(room);

            Assert.That(result.Status, Is.EqualTo(RoomResult.Error.ToString()));
        }

        [Test]
        public void TestCreateRoomUnknownPlayerReturnsError()
        {
            Room room = BuildRoom(roomOwner, TestDataFactory.PublicPrivacy);
            room.PlayerOneUsername = TestDataFactory.CreateUniqueUsername();

            RoomCreationResult result = roomService.CreateRoom(room);

            Assert.That(result.Status, Is.EqualTo(RoomResult.Error.ToString()));
        }

        [Test]
        public void TestGetRoomByNameSuccess()
        {
            Room room = BuildRoom(roomOwner, TestDataFactory.PublicPrivacy);
            roomService.CreateRoom(room);

            Room result = roomService.GetRoomByName(room.Name);

            Assert.That(result.Name, Is.EqualTo(room.Name));
        }

        [Test]
        public void TestGetRoomByNameNotFoundReturnsEmptyRoom()
        {
            Room result = roomService.GetRoomByName(TestDataFactory.CreateUniqueRoomName());

            Assert.That(result.RoomId, Is.EqualTo(0));
        }

        [Test]
        public void TestGetPublicRoomsIncludesCreatedPublicRoom()
        {
            Room room = BuildRoom(roomOwner, TestDataFactory.PublicPrivacy);
            RoomCreationResult createdRoom = roomService.CreateRoom(room);

            List<Room> result = roomService.GetPublicRooms();

            Assert.That(result.Exists(publicRoom => publicRoom.RoomId == createdRoom.Room.RoomId), Is.True);
        }

        [Test]
        public void TestGetPublicRoomsExcludesPrivateRoom()
        {
            Room room = BuildRoom(roomOwner, TestDataFactory.PrivatePrivacy);
            RoomCreationResult createdRoom = roomService.CreateRoom(room);

            List<Room> result = roomService.GetPublicRooms();

            Assert.That(result.Exists(publicRoom => publicRoom.RoomId == createdRoom.Room.RoomId), Is.False);
        }

        [Test]
        public void TestJoinRoomSuccess()
        {
            Room room = BuildRoom(roomOwner, TestDataFactory.PublicPrivacy);
            roomService.CreateRoom(room);
            PlayerEntity joiningPlayer = TestDataFactory.CreatePlayer();

            string result = roomService.JoinRoom(room, joiningPlayer.username);

            Assert.That(result, Is.EqualTo(RoomResult.Success.ToString()));
        }

        [Test]
        public void TestJoinRoomUnknownPlayerReturnsError()
        {
            Room room = BuildRoom(roomOwner, TestDataFactory.PublicPrivacy);
            roomService.CreateRoom(room);

            string result = roomService.JoinRoom(room, TestDataFactory.CreateUniqueUsername());

            Assert.That(result, Is.EqualTo(RoomResult.Error.ToString()));
        }

        [Test]
        public void TestJoinRoomFullReturnsRoomIsFull()
        {
            Room room = BuildRoom(roomOwner, TestDataFactory.PublicPrivacy);
            roomService.CreateRoom(room);
            PlayerEntity secondPlayer = TestDataFactory.CreatePlayer();
            PlayerEntity thirdPlayer = TestDataFactory.CreatePlayer();
            roomService.JoinRoom(room, secondPlayer.username);

            string result = roomService.JoinRoom(room, thirdPlayer.username);

            Assert.That(result, Is.EqualTo(RoomResult.RoomIsFull.ToString()));
        }

        [Test]
        public void TestJoinRoomAsMemberReturnsSuccess()
        {
            Room room = BuildRoom(roomOwner, TestDataFactory.PublicPrivacy);
            roomService.CreateRoom(room);

            string result = roomService.JoinRoom(room, roomOwner.username);

            Assert.That(result, Is.EqualTo(RoomResult.Success.ToString()));
        }

        [Test]
        public void TestJoinPrivateRoomReturnsError()
        {
            Room room = BuildRoom(roomOwner, TestDataFactory.PrivatePrivacy);
            roomService.CreateRoom(room);
            PlayerEntity joiningPlayer = TestDataFactory.CreatePlayer();

            string result = roomService.JoinRoom(room, joiningPlayer.username);

            Assert.That(result, Is.EqualTo(RoomResult.Error.ToString()));
        }

        [Test]
        public void TestJoinRoomWithCodeSuccess()
        {
            Room room = BuildRoom(roomOwner, TestDataFactory.PrivatePrivacy);
            RoomCreationResult createdRoom = roomService.CreateRoom(room);
            PlayerEntity joiningPlayer = TestDataFactory.CreatePlayer();

            string result = roomService.JoinRoomWithCode(
                room,
                joiningPlayer.username,
                createdRoom.Room.RoomCode);

            Assert.That(result, Is.EqualTo(RoomResult.Success.ToString()));
        }

        [Test]
        public void TestJoinRoomWithWrongCodeReturnsWrongCode()
        {
            Room room = BuildRoom(roomOwner, TestDataFactory.PrivatePrivacy);
            roomService.CreateRoom(room);
            PlayerEntity joiningPlayer = TestDataFactory.CreatePlayer();

            string result = roomService.JoinRoomWithCode(room, joiningPlayer.username, "000000");

            Assert.That(result, Is.EqualTo(RoomResult.WrongCode.ToString()));
        }

        [Test]
        public void TestJoinPublicRoomWithCodeReturnsSuccess()
        {
            Room room = BuildRoom(roomOwner, TestDataFactory.PublicPrivacy);
            RoomCreationResult createdRoom = roomService.CreateRoom(room);
            PlayerEntity joiningPlayer = TestDataFactory.CreatePlayer();

            string result = roomService.JoinRoomWithCode(
                room,
                joiningPlayer.username,
                createdRoom.Room.RoomCode);

            Assert.That(result, Is.EqualTo(RoomResult.Success.ToString()));
        }

        [Test]
        public void TestGetRoomByCodeSuccess()
        {
            Room room = BuildRoom(roomOwner, TestDataFactory.PrivatePrivacy);
            RoomCreationResult createdRoom = roomService.CreateRoom(room);

            Room result = roomService.GetRoomByCode(createdRoom.Room.RoomCode);

            Assert.That(result.RoomId, Is.EqualTo(createdRoom.Room.RoomId));
        }

        [Test]
        public void TestGetRoomByCodePublicRoomReturnsRoom()
        {
            Room room = BuildRoom(roomOwner, TestDataFactory.PublicPrivacy);
            RoomCreationResult createdRoom = roomService.CreateRoom(room);

            Room result = roomService.GetRoomByCode(createdRoom.Room.RoomCode);

            Assert.That(result.RoomId, Is.EqualTo(createdRoom.Room.RoomId));
        }

        [Test]
        public void TestCreatePublicRoomGeneratesRoomCode()
        {
            Room room = BuildRoom(roomOwner, TestDataFactory.PublicPrivacy);

            RoomCreationResult result = roomService.CreateRoom(room);

            Assert.That(result.Room.RoomCode, Is.Not.Empty);
        }

        [Test]
        public void TestGetRoomByCodeNotFoundReturnsEmptyRoom()
        {
            Room result = roomService.GetRoomByCode("000000");

            Assert.That(result.RoomId, Is.EqualTo(0));
        }

        [Test]
        public void TestJoinRoomFiveReportsReturnsPlayerBlocked()
        {
            Room room = BuildRoom(roomOwner, TestDataFactory.PublicPrivacy);
            roomService.CreateRoom(room);
            PlayerEntity reportedPlayer = CreateReportedPlayer(MaxReports);

            string result = roomService.JoinRoom(room, reportedPlayer.username);

            Assert.That(result, Is.EqualTo(RoomResult.PlayerBlocked.ToString()));
        }

        [Test]
        public void TestJoinRoomFourReportsReturnsSuccess()
        {
            Room room = BuildRoom(roomOwner, TestDataFactory.PublicPrivacy);
            roomService.CreateRoom(room);
            PlayerEntity reportedPlayer = CreateReportedPlayer(MaxReports - 1);

            string result = roomService.JoinRoom(room, reportedPlayer.username);

            Assert.That(result, Is.EqualTo(RoomResult.Success.ToString()));
        }

        [Test]
        public void TestJoinRoomWithCodeFiveReportsReturnsPlayerBlocked()
        {
            Room room = BuildRoom(roomOwner, TestDataFactory.PrivatePrivacy);
            RoomCreationResult createdRoom = roomService.CreateRoom(room);
            PlayerEntity reportedPlayer = CreateReportedPlayer(MaxReports);

            string result = roomService.JoinRoomWithCode(
                room,
                reportedPlayer.username,
                createdRoom.Room.RoomCode);

            Assert.That(result, Is.EqualTo(RoomResult.PlayerBlocked.ToString()));
        }

        [Test]
        public void TestCreateRoomFiveReportsReturnsPlayerBlocked()
        {
            PlayerEntity reportedPlayer = CreateReportedPlayer(MaxReports);
            Room room = BuildRoom(reportedPlayer, TestDataFactory.PublicPrivacy);

            RoomCreationResult result = roomService.CreateRoom(room);

            Assert.That(result.Status, Is.EqualTo(RoomResult.PlayerBlocked.ToString()));
        }

        [Test]
        public void TestJoinRoomBlockExpiredReturnsSuccess()
        {
            Room room = BuildRoom(roomOwner, TestDataFactory.PublicPrivacy);
            roomService.CreateRoom(room);
            PlayerEntity reportedPlayer = CreateReportedPlayer(MaxReports);
            TestDatabase.SetBlockedUntil(reportedPlayer.player_id, DateTime.UtcNow.AddMinutes(-1));

            string result = roomService.JoinRoom(room, reportedPlayer.username);

            Assert.That(result, Is.EqualTo(RoomResult.Success.ToString()));
        }

        [Test]
        public void TestJoinRoomBlockExpiredDeletesReports()
        {
            Room room = BuildRoom(roomOwner, TestDataFactory.PublicPrivacy);
            roomService.CreateRoom(room);
            PlayerEntity reportedPlayer = CreateReportedPlayer(MaxReports);
            TestDatabase.SetBlockedUntil(reportedPlayer.player_id, DateTime.UtcNow.AddMinutes(-1));

            roomService.JoinRoom(room, reportedPlayer.username);

            Assert.That(TestDatabase.CountReportsAgainst(reportedPlayer.player_id), Is.EqualTo(0));
        }

        [Test]
        public void TestJoinRoomBlockedMemberReturnsSuccess()
        {
            Room room = BuildRoom(roomOwner, TestDataFactory.PublicPrivacy);
            roomService.CreateRoom(room);
            TestDatabase.SeedReports(roomOwner.player_id, TestDataFactory.CreatePlayer().player_id, MaxReports);

            string result = roomService.JoinRoom(room, roomOwner.username);

            Assert.That(result, Is.EqualTo(RoomResult.Success.ToString()));
        }

        [Test]
        public void TestInviteFriendToRoomRoomNotFoundThrowsRoomNotFound()
        {
            PlayerEntity friend = CreateFriendOf(roomOwner);

            AssertInviteFault(
                () => roomService.InviteFriendToRoom(InvalidRoomId, roomOwner.username, friend.username),
                ErrorMessages.RoomNotFound);
        }

        [Test]
        public void TestInviteFriendToRoomFriendNotFoundThrowsPlayerNotFound()
        {
            RoomCreationResult created = roomService.CreateRoom(BuildRoom(roomOwner, TestDataFactory.PublicPrivacy));

            AssertInviteFault(
                () => roomService.InviteFriendToRoom(created.Room.RoomId, roomOwner.username, "servertest_missing"),
                ErrorMessages.PlayerNotFound);
        }

        [Test]
        public void TestInviteFriendToRoomInviterNotMemberThrowsNotRoomMember()
        {
            RoomCreationResult created = roomService.CreateRoom(BuildRoom(roomOwner, TestDataFactory.PublicPrivacy));
            PlayerEntity stranger = TestDataFactory.CreatePlayer();
            PlayerEntity friend = CreateFriendOf(stranger);

            AssertInviteFault(
                () => roomService.InviteFriendToRoom(created.Room.RoomId, stranger.username, friend.username),
                ErrorMessages.NotRoomMember);
        }

        [Test]
        public void TestInviteFriendToRoomRoomFullThrowsRoomFull()
        {
            Room room = BuildRoom(roomOwner, TestDataFactory.PublicPrivacy);
            RoomCreationResult created = roomService.CreateRoom(room);
            roomService.JoinRoom(room, TestDataFactory.CreatePlayer().username);
            PlayerEntity friend = CreateFriendOf(roomOwner);

            AssertInviteFault(
                () => roomService.InviteFriendToRoom(created.Room.RoomId, roomOwner.username, friend.username),
                ErrorMessages.RoomFull);
        }

        [Test]
        public void TestInviteFriendToRoomNotFriendsThrowsNotFriends()
        {
            RoomCreationResult created = roomService.CreateRoom(BuildRoom(roomOwner, TestDataFactory.PublicPrivacy));
            PlayerEntity stranger = TestDataFactory.CreatePlayer();

            AssertInviteFault(
                () => roomService.InviteFriendToRoom(created.Room.RoomId, roomOwner.username, stranger.username),
                ErrorMessages.NotFriends);
        }

        [Test]
        public void TestInviteFriendToRoomSmtpUnreachableThrowsSmtpServerError()
        {
            RoomCreationResult created = roomService.CreateRoom(BuildRoom(roomOwner, TestDataFactory.PublicPrivacy));
            PlayerEntity friend = CreateFriendOf(roomOwner);

            AssertInviteFault(
                () => roomService.InviteFriendToRoom(created.Room.RoomId, roomOwner.username, friend.username),
                ErrorMessages.SmtpServerError);
        }

        [Test]
        public void TestCreateRoomDuplicateNameLeavesSingleRoom()
        {
            Room firstRoom = BuildRoom(roomOwner, TestDataFactory.PublicPrivacy);
            roomService.CreateRoom(firstRoom);
            Room duplicateRoom = BuildRoom(roomOwner, TestDataFactory.PublicPrivacy);
            duplicateRoom.Name = firstRoom.Name;

            roomService.CreateRoom(duplicateRoom);

            Assert.That(TestDatabase.CountRoomsNamed(firstRoom.Name), Is.EqualTo(1));
        }

        [Test]
        public void TestCreateRoomPersistsOwnerAsPlayerOne()
        {
            RoomCreationResult created = roomService.CreateRoom(BuildRoom(roomOwner, TestDataFactory.PublicPrivacy));

            Assert.That(TestDatabase.GetRoomPlayerOneId(created.Room.RoomId), Is.EqualTo(roomOwner.player_id));
        }

        [Test]
        public void TestJoinRoomTwiceKeepsSinglePlayerTwo()
        {
            Room room = BuildRoom(roomOwner, TestDataFactory.PublicPrivacy);
            RoomCreationResult created = roomService.CreateRoom(room);
            PlayerEntity joiningPlayer = TestDataFactory.CreatePlayer();
            roomService.JoinRoom(room, joiningPlayer.username);

            roomService.JoinRoom(room, joiningPlayer.username);

            Assert.That(TestDatabase.GetRoomPlayerTwoId(created.Room.RoomId), Is.EqualTo(joiningPlayer.player_id));
        }

        [Test]
        public void TestJoinRoomSuccessSetsPlayerTwo()
        {
            Room room = BuildRoom(roomOwner, TestDataFactory.PublicPrivacy);
            RoomCreationResult created = roomService.CreateRoom(room);
            PlayerEntity joiningPlayer = TestDataFactory.CreatePlayer();

            roomService.JoinRoom(room, joiningPlayer.username);

            Assert.That(TestDatabase.GetRoomPlayerTwoId(created.Room.RoomId), Is.EqualTo(joiningPlayer.player_id));
        }

        [Test]
        public void TestGetRoomByNameDoesNotChangeRoomSlots()
        {
            Room room = BuildRoom(roomOwner, TestDataFactory.PublicPrivacy);
            RoomCreationResult created = roomService.CreateRoom(room);

            roomService.GetRoomByName(room.Name);

            Assert.That(TestDatabase.GetRoomPlayerTwoId(created.Room.RoomId), Is.Null);
        }

        [Test]
        public void TestGetRoomByIdSuccessReturnsRoom()
        {
            RoomCreationResult created = roomService.CreateRoom(BuildRoom(roomOwner, TestDataFactory.PublicPrivacy));

            Room result = roomService.GetRoomById(created.Room.RoomId);

            Assert.That(result.RoomId, Is.EqualTo(created.Room.RoomId));
        }

        [Test]
        public void TestGetRoomByIdZeroReturnsEmptyRoom()
        {
            Room result = roomService.GetRoomById(InvalidRoomId);

            Assert.That(result.RoomId, Is.EqualTo(0));
        }

        [Test]
        public void TestGetRoomByCodeMalformedReturnsEmptyRoom()
        {
            Room result = roomService.GetRoomByCode(MalformedRoomCode);

            Assert.That(result.RoomId, Is.EqualTo(0));
        }

        [Test]
        public void TestCreatePrivateRoomCodeHasSixDigits()
        {
            RoomCreationResult result = roomService.CreateRoom(BuildRoom(roomOwner, TestDataFactory.PrivatePrivacy));

            Assert.That(result.Room.RoomCode, Does.Match(SixDigitsPattern));
        }

        [Test]
        public void TestCreateRoomNullRoomThrowsArgumentNull()
        {
            Assert.Throws<ArgumentNullException>(() => roomService.CreateRoom(null));
        }

        [Test]
        public void TestJoinRoomNullRoomThrowsArgumentNull()
        {
            Assert.Throws<ArgumentNullException>(() => roomService.JoinRoom(null, roomOwner.username));
        }

        [Test]
        public void TestJoinRoomNullUsernameThrowsArgumentNull()
        {
            Room room = BuildRoom(roomOwner, TestDataFactory.PublicPrivacy);

            Assert.Throws<ArgumentNullException>(() => roomService.JoinRoom(room, null));
        }

        [Test]
        public void TestJoinRoomWithCodeNullRoomThrowsArgumentNull()
        {
            Assert.Throws<ArgumentNullException>(
                () => roomService.JoinRoomWithCode(null, roomOwner.username, UnknownRoomCode));
        }

        [Test]
        public void TestJoinRoomWithCodeNullCodeThrowsArgumentNull()
        {
            Room room = BuildRoom(roomOwner, TestDataFactory.PrivatePrivacy);

            Assert.Throws<ArgumentNullException>(() => roomService.JoinRoomWithCode(room, roomOwner.username, null));
        }

        [Test]
        public void TestGetRoomByNameNullThrowsArgumentNull()
        {
            Assert.Throws<ArgumentNullException>(() => roomService.GetRoomByName(null));
        }

        [Test]
        public void TestGetRoomByCodeNullThrowsArgumentNull()
        {
            Assert.Throws<ArgumentNullException>(() => roomService.GetRoomByCode(null));
        }

        [Test]
        public void TestInviteFriendToRoomNullFriendThrowsArgumentNull()
        {
            RoomCreationResult created = roomService.CreateRoom(BuildRoom(roomOwner, TestDataFactory.PublicPrivacy));

            Assert.Throws<ArgumentNullException>(
                () => roomService.InviteFriendToRoom(created.Room.RoomId, roomOwner.username, null));
        }

        [Test]
        public void TestInviteFriendToRoomNegativeRoomIdThrowsRoomNotFound()
        {
            PlayerEntity friend = CreateFriendOf(roomOwner);

            AssertInviteFault(
                () => roomService.InviteFriendToRoom(NegativeRoomId, roomOwner.username, friend.username),
                ErrorMessages.RoomNotFound);
        }

        [Test]
        public void TestInviteFriendToRoomSmtpUnreachableLeavesRoomUnchanged()
        {
            RoomCreationResult created = roomService.CreateRoom(BuildRoom(roomOwner, TestDataFactory.PublicPrivacy));
            PlayerEntity friend = CreateFriendOf(roomOwner);

            Assert.That(
                () => InviteFriendToRoomWithoutChangingSlot(created.Room.RoomId, friend.username),
                Throws.TypeOf<FaultException<ErrorMessage>>()
                    .With.Property("Detail").Property("Message").EqualTo(ErrorMessages.SmtpServerError.ToString()));
        }

        [Test]
        public void TestGetPublicRoomsNoRoomsReturnsEmptyList()
        {
            List<Room> result = roomService.GetPublicRooms();

            Assert.That(result.Exists(publicRoom => publicRoom.Name.StartsWith(TestDataFactory.Prefix)), Is.False);
        }

        [Test]
        public void TestGetPublicRoomsReturnsCreatedRoomGamemode()
        {
            Room room = BuildRoom(roomOwner, TestDataFactory.PublicPrivacy);
            roomService.CreateRoom(room);

            List<Room> result = roomService.GetPublicRooms();

            Assert.That(result.Find(publicRoom => publicRoom.Name == room.Name).Gamemode,
                Is.EqualTo(TestDataFactory.DefaultGamemode));
        }

        [Test]
        public void TestGetPublicRoomsTwoRoomsReturnsBoth()
        {
            roomService.CreateRoom(BuildRoom(roomOwner, TestDataFactory.PublicPrivacy));
            roomService.CreateRoom(BuildRoom(TestDataFactory.CreatePlayer(), TestDataFactory.PublicPrivacy));

            List<Room> result = roomService.GetPublicRooms();

            Assert.That(result.FindAll(publicRoom => publicRoom.Name.StartsWith(TestDataFactory.Prefix)).Count,
                Is.EqualTo(TwoRooms));
        }

        [Test]
        public void TestCreateRoomNameAtLimitReturnsSuccess()
        {
            RoomCreationResult result = roomService.CreateRoom(BuildNamedRoom(BuildNameOfLength(MaxRoomNameLength)));

            Assert.That(result.Status, Is.EqualTo(RoomResult.Success.ToString()));
        }

        [Test]
        public void TestCreateRoomNameOverLimitReturnsError()
        {
            RoomCreationResult result = roomService.CreateRoom(
                BuildNamedRoom(BuildNameOfLength(MaxRoomNameLength + 1)));

            Assert.That(result.Status, Is.EqualTo(RoomResult.Error.ToString()));
        }

        [Test]
        public void TestCreateRoomNameOverLimitCreatesNoRoom()
        {
            string name = BuildNameOfLength(MaxRoomNameLength + 1);

            roomService.CreateRoom(BuildNamedRoom(name));

            Assert.That(TestDatabase.CountRoomsNamed(name), Is.EqualTo(0));
        }

        [Test]
        public void TestCreateRoomEmptyNameReturnsError()
        {
            RoomCreationResult result = roomService.CreateRoom(BuildNamedRoom(string.Empty));

            Assert.That(result.Status, Is.EqualTo(RoomResult.Error.ToString()));
        }

        [Test]
        public void TestCreateRoomWhitespaceNameReturnsError()
        {
            RoomCreationResult result = roomService.CreateRoom(BuildNamedRoom("   "));

            Assert.That(result.Status, Is.EqualTo(RoomResult.Error.ToString()));
        }

        [Test]
        public void TestCreateRoomNullNameReturnsError()
        {
            RoomCreationResult result = roomService.CreateRoom(BuildNamedRoom(null));

            Assert.That(result.Status, Is.EqualTo(RoomResult.Error.ToString()));
        }

        [Test]
        public void TestCreateRoomNullPrivacyReturnsError()
        {
            Room room = BuildRoom(roomOwner, null);

            RoomCreationResult result = roomService.CreateRoom(room);

            Assert.That(result.Status, Is.EqualTo(RoomResult.Error.ToString()));
        }

        [Test]
        public void TestCreateRoomUnknownPrivacyReturnsError()
        {
            Room room = BuildRoom(roomOwner, "Hidden");

            RoomCreationResult result = roomService.CreateRoom(room);

            Assert.That(result.Status, Is.EqualTo(RoomResult.Error.ToString()));
        }

        [Test]
        public void TestCreateRoomNullGamemodeReturnsError()
        {
            Room room = BuildRoom(roomOwner, TestDataFactory.PublicPrivacy);
            room.Gamemode = null;

            RoomCreationResult result = roomService.CreateRoom(room);

            Assert.That(result.Status, Is.EqualTo(RoomResult.Error.ToString()));
        }

        [Test]
        public void TestCreateRoomNullDifficultyReturnsError()
        {
            Room room = BuildRoom(roomOwner, TestDataFactory.PublicPrivacy);
            room.Difficulty = null;

            RoomCreationResult result = roomService.CreateRoom(room);

            Assert.That(result.Status, Is.EqualTo(RoomResult.Error.ToString()));
        }

        [Test]
        public void TestCreateRoomUnknownDifficultyReturnsError()
        {
            Room room = BuildRoom(roomOwner, TestDataFactory.PublicPrivacy);
            room.Difficulty = "Impossible";

            RoomCreationResult result = roomService.CreateRoom(room);

            Assert.That(result.Status, Is.EqualTo(RoomResult.Error.ToString()));
        }

        [Test]
        public void TestCreateRoomNullOwnerReturnsError()
        {
            Room room = BuildRoom(roomOwner, TestDataFactory.PublicPrivacy);
            room.PlayerOneUsername = null;

            RoomCreationResult result = roomService.CreateRoom(room);

            Assert.That(result.Status, Is.EqualTo(RoomResult.Error.ToString()));
        }

        [Test]
        public void TestCreateRoomErrorCreatesNoRoom()
        {
            Room room = BuildRoom(roomOwner, TestDataFactory.PublicPrivacy);
            room.Gamemode = "UnknownGamemode";

            roomService.CreateRoom(room);

            Assert.That(TestDatabase.CountRoomsNamed(room.Name), Is.EqualTo(0));
        }

        [Test]
        public void TestCreateRoomNameWithSpacesIsTrimmed()
        {
            string name = TestDataFactory.CreateUniqueRoomName();

            RoomCreationResult result = roomService.CreateRoom(BuildNamedRoom("  " + name + "  "));

            Assert.That(result.Room.Name, Is.EqualTo(name));
        }

        [Test]
        public void TestCreateRoomNameDifferentCaseReturnsRoomNameTaken()
        {
            Room firstRoom = BuildRoom(roomOwner, TestDataFactory.PublicPrivacy);
            roomService.CreateRoom(firstRoom);

            RoomCreationResult result = roomService.CreateRoom(BuildNamedRoom(firstRoom.Name.ToUpperInvariant()));

            Assert.That(result.Status, Is.EqualTo(RoomResult.RoomNameTaken.ToString()));
        }

        [Test]
        public void TestCreateRoomSuccessReturnsPositiveRoomId()
        {
            RoomCreationResult result = roomService.CreateRoom(BuildRoom(roomOwner, TestDataFactory.PublicPrivacy));

            Assert.That(result.Room.RoomId, Is.GreaterThan(0));
        }

        [Test]
        public void TestCreateRoomSuccessLeavesPlayerTwoEmpty()
        {
            RoomCreationResult result = roomService.CreateRoom(BuildRoom(roomOwner, TestDataFactory.PublicPrivacy));

            Assert.That(TestDatabase.GetRoomPlayerTwoId(result.Room.RoomId), Is.Null);
        }

        [Test]
        public void TestCreateTwoRoomsGeneratesDifferentCodes()
        {
            RoomCreationResult first = roomService.CreateRoom(BuildRoom(roomOwner, TestDataFactory.PublicPrivacy));
            Room secondRoom = BuildRoom(TestDataFactory.CreatePlayer(), TestDataFactory.PublicPrivacy);

            RoomCreationResult second = roomService.CreateRoom(secondRoom);

            Assert.That(second.Room.RoomCode, Is.Not.EqualTo(first.Room.RoomCode));
        }

        [Test]
        public void TestCreateRoomBlockedCreatesNoRoom()
        {
            PlayerEntity reportedPlayer = CreateReportedPlayer(MaxReports);
            Room room = BuildRoom(reportedPlayer, TestDataFactory.PublicPrivacy);

            roomService.CreateRoom(room);

            Assert.That(TestDatabase.CountRoomsNamed(room.Name), Is.EqualTo(0));
        }

        [Test]
        public void TestCreateRoomFourReportsReturnsSuccess()
        {
            Room room = BuildRoom(CreateReportedPlayer(MaxReports - 1), TestDataFactory.PublicPrivacy);

            RoomCreationResult result = roomService.CreateRoom(room);

            Assert.That(result.Status, Is.EqualTo(RoomResult.Success.ToString()));
        }

        [Test]
        public void TestJoinRoomEmptyNameReturnsError()
        {
            Room room = BuildNamedRoom(string.Empty);

            string result = roomService.JoinRoom(room, roomOwner.username);

            Assert.That(result, Is.EqualTo(RoomResult.Error.ToString()));
        }

        [Test]
        public void TestJoinRoomWhitespaceNameReturnsError()
        {
            string result = roomService.JoinRoom(BuildNamedRoom("   "), roomOwner.username);

            Assert.That(result, Is.EqualTo(RoomResult.Error.ToString()));
        }

        [Test]
        public void TestJoinRoomNonexistentRoomReturnsError()
        {
            string result = roomService.JoinRoom(
                BuildRoom(roomOwner, TestDataFactory.PublicPrivacy),
                TestDataFactory.CreatePlayer().username);

            Assert.That(result, Is.EqualTo(RoomResult.Error.ToString()));
        }

        [Test]
        public void TestJoinRoomOwnerKeepsPlayerTwoEmpty()
        {
            Room room = BuildRoom(roomOwner, TestDataFactory.PublicPrivacy);
            RoomCreationResult created = roomService.CreateRoom(room);

            roomService.JoinRoom(room, roomOwner.username);

            Assert.That(TestDatabase.GetRoomPlayerTwoId(created.Room.RoomId), Is.Null);
        }

        [Test]
        public void TestJoinRoomFullKeepsOriginalPlayerTwo()
        {
            Room room = BuildRoom(roomOwner, TestDataFactory.PublicPrivacy);
            RoomCreationResult created = roomService.CreateRoom(room);
            PlayerEntity secondPlayer = TestDataFactory.CreatePlayer();
            roomService.JoinRoom(room, secondPlayer.username);

            roomService.JoinRoom(room, TestDataFactory.CreatePlayer().username);

            Assert.That(TestDatabase.GetRoomPlayerTwoId(created.Room.RoomId), Is.EqualTo(secondPlayer.player_id));
        }

        [Test]
        public void TestJoinRoomBlockedKeepsPlayerTwoEmpty()
        {
            Room room = BuildRoom(roomOwner, TestDataFactory.PublicPrivacy);
            RoomCreationResult created = roomService.CreateRoom(room);

            roomService.JoinRoom(room, CreateReportedPlayer(MaxReports).username);

            Assert.That(TestDatabase.GetRoomPlayerTwoId(created.Room.RoomId), Is.Null);
        }

        [Test]
        public void TestJoinPrivateRoomKeepsPlayerTwoEmpty()
        {
            Room room = BuildRoom(roomOwner, TestDataFactory.PrivatePrivacy);
            RoomCreationResult created = roomService.CreateRoom(room);

            roomService.JoinRoom(room, TestDataFactory.CreatePlayer().username);

            Assert.That(TestDatabase.GetRoomPlayerTwoId(created.Room.RoomId), Is.Null);
        }

        [Test]
        public void TestJoinRoomNameDifferentCaseReturnsSuccess()
        {
            Room room = BuildRoom(roomOwner, TestDataFactory.PublicPrivacy);
            roomService.CreateRoom(room);
            Room upperRoom = BuildNamedRoom(room.Name.ToUpperInvariant());

            string result = roomService.JoinRoom(upperRoom, TestDataFactory.CreatePlayer().username);

            Assert.That(result, Is.EqualTo(RoomResult.Success.ToString()));
        }

        [Test]
        public void TestJoinRoomWithCodeCodeWithSpacesReturnsSuccess()
        {
            Room room = BuildRoom(roomOwner, TestDataFactory.PrivatePrivacy);
            RoomCreationResult created = roomService.CreateRoom(room);

            string result = roomService.JoinRoomWithCode(
                room,
                TestDataFactory.CreatePlayer().username,
                " " + created.Room.RoomCode + " ");

            Assert.That(result, Is.EqualTo(RoomResult.Success.ToString()));
        }

        [Test]
        public void TestJoinRoomWithCodeEmptyCodeReturnsWrongCode()
        {
            Room room = BuildRoom(roomOwner, TestDataFactory.PrivatePrivacy);
            roomService.CreateRoom(room);

            string result = roomService.JoinRoomWithCode(room, TestDataFactory.CreatePlayer().username, string.Empty);

            Assert.That(result, Is.EqualTo(RoomResult.WrongCode.ToString()));
        }

        [Test]
        public void TestJoinRoomWithCodeWhitespaceCodeReturnsWrongCode()
        {
            Room room = BuildRoom(roomOwner, TestDataFactory.PrivatePrivacy);
            roomService.CreateRoom(room);

            string result = roomService.JoinRoomWithCode(room, TestDataFactory.CreatePlayer().username, "   ");

            Assert.That(result, Is.EqualTo(RoomResult.WrongCode.ToString()));
        }

        [Test]
        public void TestJoinRoomWithCodeShorterCodeReturnsWrongCode()
        {
            Room room = BuildRoom(roomOwner, TestDataFactory.PrivatePrivacy);
            RoomCreationResult created = roomService.CreateRoom(room);
            string shortCode = created.Room.RoomCode.Substring(0, RoomCodeLength - 1);

            string result = roomService.JoinRoomWithCode(room, TestDataFactory.CreatePlayer().username, shortCode);

            Assert.That(result, Is.EqualTo(RoomResult.WrongCode.ToString()));
        }

        [Test]
        public void TestJoinRoomWithCodeLongerCodeReturnsWrongCode()
        {
            Room room = BuildRoom(roomOwner, TestDataFactory.PrivatePrivacy);
            RoomCreationResult created = roomService.CreateRoom(room);
            string longCode = created.Room.RoomCode + "1";

            string result = roomService.JoinRoomWithCode(room, TestDataFactory.CreatePlayer().username, longCode);

            Assert.That(result, Is.EqualTo(RoomResult.WrongCode.ToString()));
        }

        [Test]
        public void TestJoinRoomWithCodeNonexistentRoomReturnsError()
        {
            string result = roomService.JoinRoomWithCode(
                BuildRoom(roomOwner, TestDataFactory.PrivatePrivacy),
                TestDataFactory.CreatePlayer().username,
                UnknownRoomCode);

            Assert.That(result, Is.EqualTo(RoomResult.Error.ToString()));
        }

        [Test]
        public void TestJoinRoomWithCodeUnknownPlayerReturnsError()
        {
            Room room = BuildRoom(roomOwner, TestDataFactory.PrivatePrivacy);
            RoomCreationResult created = roomService.CreateRoom(room);

            string result = roomService.JoinRoomWithCode(
                room,
                TestDataFactory.CreateUniqueUsername(),
                created.Room.RoomCode);

            Assert.That(result, Is.EqualTo(RoomResult.Error.ToString()));
        }

        [Test]
        public void TestJoinRoomWithCodeEmptyRoomNameReturnsError()
        {
            Room room = BuildNamedRoom(string.Empty);

            string result = roomService.JoinRoomWithCode(room, roomOwner.username, UnknownRoomCode);

            Assert.That(result, Is.EqualTo(RoomResult.Error.ToString()));
        }

        [Test]
        public void TestJoinRoomWithWrongCodeKeepsPlayerTwoEmpty()
        {
            Room room = BuildRoom(roomOwner, TestDataFactory.PrivatePrivacy);
            RoomCreationResult created = roomService.CreateRoom(room);

            roomService.JoinRoomWithCode(room, TestDataFactory.CreatePlayer().username, WrongCodeValue);

            Assert.That(TestDatabase.GetRoomPlayerTwoId(created.Room.RoomId), Is.Null);
        }

        [Test]
        public void TestJoinRoomWithCodeFullRoomReturnsRoomIsFull()
        {
            Room room = BuildRoom(roomOwner, TestDataFactory.PrivatePrivacy);
            RoomCreationResult created = roomService.CreateRoom(room);
            roomService.JoinRoomWithCode(room, TestDataFactory.CreatePlayer().username, created.Room.RoomCode);

            string result = roomService.JoinRoomWithCode(
                room,
                TestDataFactory.CreatePlayer().username,
                created.Room.RoomCode);

            Assert.That(result, Is.EqualTo(RoomResult.RoomIsFull.ToString()));
        }

        [Test]
        public void TestJoinRoomWithCodeTwiceKeepsSinglePlayerTwo()
        {
            Room room = BuildRoom(roomOwner, TestDataFactory.PrivatePrivacy);
            RoomCreationResult created = roomService.CreateRoom(room);
            PlayerEntity joiningPlayer = TestDataFactory.CreatePlayer();
            roomService.JoinRoomWithCode(room, joiningPlayer.username, created.Room.RoomCode);

            roomService.JoinRoomWithCode(room, joiningPlayer.username, created.Room.RoomCode);

            Assert.That(TestDatabase.GetRoomPlayerTwoId(created.Room.RoomId), Is.EqualTo(joiningPlayer.player_id));
        }

        [Test]
        public void TestJoinRoomWithCodeMemberWrongCodeReturnsSuccess()
        {
            Room room = BuildRoom(roomOwner, TestDataFactory.PrivatePrivacy);
            roomService.CreateRoom(room);

            string result = roomService.JoinRoomWithCode(room, roomOwner.username, WrongCodeValue);

            Assert.That(result, Is.EqualTo(RoomResult.Success.ToString()));
        }

        [Test]
        public void TestGetRoomByNameEmptyReturnsEmptyRoom()
        {
            Room result = roomService.GetRoomByName(string.Empty);

            Assert.That(result.RoomId, Is.EqualTo(0));
        }

        [Test]
        public void TestGetRoomByNameWhitespaceReturnsEmptyRoom()
        {
            Room result = roomService.GetRoomByName("   ");

            Assert.That(result.RoomId, Is.EqualTo(0));
        }

        [Test]
        public void TestGetRoomByNameDifferentCaseReturnsRoom()
        {
            Room room = BuildRoom(roomOwner, TestDataFactory.PublicPrivacy);
            roomService.CreateRoom(room);

            Room result = roomService.GetRoomByName(room.Name.ToUpperInvariant());

            Assert.That(result.RoomId, Is.Not.EqualTo(0));
        }

        [Test]
        public void TestGetRoomByNameReturnsOwnerUsername()
        {
            Room room = BuildRoom(roomOwner, TestDataFactory.PublicPrivacy);
            roomService.CreateRoom(room);

            Room result = roomService.GetRoomByName(room.Name);

            Assert.That(result.PlayerOneUsername, Is.EqualTo(roomOwner.username));
        }

        [Test]
        public void TestGetRoomByIdNegativeReturnsEmptyRoom()
        {
            Room result = roomService.GetRoomById(NegativeRoomId);

            Assert.That(result.RoomId, Is.EqualTo(0));
        }

        [Test]
        public void TestGetRoomByIdMinValueReturnsEmptyRoom()
        {
            Room result = roomService.GetRoomById(int.MinValue);

            Assert.That(result.RoomId, Is.EqualTo(0));
        }

        [Test]
        public void TestGetRoomByIdMaxValueReturnsEmptyRoom()
        {
            Room result = roomService.GetRoomById(int.MaxValue);

            Assert.That(result.RoomId, Is.EqualTo(0));
        }

        [Test]
        public void TestGetRoomByIdAfterJoinReturnsPlayerTwo()
        {
            Room room = BuildRoom(roomOwner, TestDataFactory.PublicPrivacy);
            RoomCreationResult created = roomService.CreateRoom(room);
            PlayerEntity joiningPlayer = TestDataFactory.CreatePlayer();
            roomService.JoinRoom(room, joiningPlayer.username);

            Room result = roomService.GetRoomById(created.Room.RoomId);

            Assert.That(result.PlayerTwoUsername, Is.EqualTo(joiningPlayer.username));
        }

        [Test]
        public void TestGetRoomByCodeEmptyReturnsEmptyRoom()
        {
            Room result = roomService.GetRoomByCode(string.Empty);

            Assert.That(result.RoomId, Is.EqualTo(0));
        }

        [Test]
        public void TestGetRoomByCodeWhitespaceReturnsEmptyRoom()
        {
            Room result = roomService.GetRoomByCode("   ");

            Assert.That(result.RoomId, Is.EqualTo(0));
        }

        [Test]
        public void TestGetRoomByCodeShorterCodeReturnsEmptyRoom()
        {
            RoomCreationResult created = roomService.CreateRoom(BuildRoom(roomOwner, TestDataFactory.PublicPrivacy));

            Room result = roomService.GetRoomByCode(created.Room.RoomCode.Substring(0, RoomCodeLength - 1));

            Assert.That(result.RoomId, Is.EqualTo(0));
        }

        [Test]
        public void TestGetRoomByCodeLongerCodeReturnsEmptyRoom()
        {
            RoomCreationResult created = roomService.CreateRoom(BuildRoom(roomOwner, TestDataFactory.PublicPrivacy));

            Room result = roomService.GetRoomByCode(created.Room.RoomCode + "1");

            Assert.That(result.RoomId, Is.EqualTo(0));
        }

        [Test]
        public void TestGetRoomByCodeWithSpacesReturnsRoom()
        {
            RoomCreationResult created = roomService.CreateRoom(BuildRoom(roomOwner, TestDataFactory.PublicPrivacy));

            Room result = roomService.GetRoomByCode(" " + created.Room.RoomCode + " ");

            Assert.That(result.RoomId, Is.EqualTo(created.Room.RoomId));
        }

        [Test]
        public void TestInviteFriendToRoomNullInviterThrowsArgumentNull()
        {
            RoomCreationResult created = roomService.CreateRoom(BuildRoom(roomOwner, TestDataFactory.PublicPrivacy));
            PlayerEntity friend = CreateFriendOf(roomOwner);

            Assert.Throws<ArgumentNullException>(
                () => roomService.InviteFriendToRoom(created.Room.RoomId, null, friend.username));
        }

        [Test]
        public void TestInviteFriendToRoomInviterNotFoundThrowsPlayerNotFound()
        {
            RoomCreationResult created = roomService.CreateRoom(BuildRoom(roomOwner, TestDataFactory.PublicPrivacy));
            PlayerEntity friend = CreateFriendOf(roomOwner);

            AssertInviteFault(
                () => roomService.InviteFriendToRoom(
                    created.Room.RoomId,
                    TestDataFactory.CreateUniqueUsername(),
                    friend.username),
                ErrorMessages.PlayerNotFound);
        }

        [Test]
        public void TestInviteFriendToRoomPendingRequestThrowsNotFriends()
        {
            RoomCreationResult created = roomService.CreateRoom(BuildRoom(roomOwner, TestDataFactory.PublicPrivacy));
            PlayerEntity pendingFriend = TestDataFactory.CreatePlayer();
            new FriendsService().SendFriendRequest(pendingFriend.player_id, roomOwner.player_id);

            AssertInviteFault(
                () => roomService.InviteFriendToRoom(
                    created.Room.RoomId,
                    roomOwner.username,
                    pendingFriend.username),
                ErrorMessages.NotFriends);
        }

        [Test]
        public void TestInviteFriendToRoomSelfInviteThrowsNotFriends()
        {
            RoomCreationResult created = roomService.CreateRoom(BuildRoom(roomOwner, TestDataFactory.PublicPrivacy));

            AssertInviteFault(
                () => roomService.InviteFriendToRoom(
                    created.Room.RoomId,
                    roomOwner.username,
                    roomOwner.username),
                ErrorMessages.NotFriends);
        }

        [Test]
        public void TestInviteFriendToRoomPlayerTwoInviterThrowsRoomFull()
        {
            Room room = BuildRoom(roomOwner, TestDataFactory.PublicPrivacy);
            RoomCreationResult created = roomService.CreateRoom(room);
            PlayerEntity guest = TestDataFactory.CreatePlayer();
            roomService.JoinRoom(room, guest.username);
            PlayerEntity friend = CreateFriendOf(guest);

            AssertInviteFault(
                () => roomService.InviteFriendToRoom(created.Room.RoomId, guest.username, friend.username),
                ErrorMessages.RoomFull);
        }

        private void AssertInviteFault(Action action, ErrorMessages expected)
        {
            Assert.That(
                action,
                Throws.TypeOf<FaultException<ErrorMessage>>()
                    .With.Property("Detail").Property("Message").EqualTo(expected.ToString()));
        }

        private void InviteFriendToRoomWithoutChangingSlot(int roomId, string friendUsername)
        {
            try
            {
                roomService.InviteFriendToRoom(roomId, roomOwner.username, friendUsername);
            }
            catch (FaultException<ErrorMessage>)
            {
                if (TestDatabase.GetRoomPlayerTwoId(roomId) != null)
                {
                    throw new InvalidOperationException("The failed invitation changed the room slot.");
                }

                throw;
            }
        }

        private static string BuildNameOfLength(int length)
        {
            return TestDataFactory.Prefix + new string('a', length - TestDataFactory.Prefix.Length);
        }

        private Room BuildNamedRoom(string name)
        {
            Room room = BuildRoom(roomOwner, TestDataFactory.PublicPrivacy);
            room.Name = name;
            return room;
        }

        private static PlayerEntity CreateFriendOf(PlayerEntity player)
        {
            var friendsService = new FriendsService();
            PlayerEntity friend = TestDataFactory.CreatePlayer();
            friendsService.SendFriendRequest(friend.player_id, player.player_id);
            var request = friendsService.GetFriendRequest(friend.player_id, player.player_id);
            friendsService.AcceptFriendRequest(request.FriendshipId);
            return friend;
        }

        private PlayerEntity CreateReportedPlayer(int reportCount)
        {
            PlayerEntity reportedPlayer = TestDataFactory.CreatePlayer();
            PlayerEntity reporter = TestDataFactory.CreatePlayer();
            TestDatabase.SeedReports(reportedPlayer.player_id, reporter.player_id, reportCount);
            return reportedPlayer;
        }

        private Room BuildRoom(PlayerEntity owner, string privacy)
        {
            return new Room
            {
                Name = TestDataFactory.CreateUniqueRoomName(),
                Gamemode = TestDataFactory.DefaultGamemode,
                Difficulty = TestDataFactory.DefaultDifficulty,
                PlayerOneUsername = owner.username,
                RoomPrivacy = privacy
            };
        }
    }
}
