using MasterMind_Server.Contracts;
using MasterMind_Server.Repositories.Enums;
using MasterMind_Server.Services;
using MasterMind_Server.Tests.TestSupport;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using PlayerContract = MasterMind_Server.Contracts.Player;
using PlayerEntity = MasterMind_Server.Data.Player;

namespace MasterMind_Server.Tests
{
    [TestFixture]
    [NonParallelizable]
    public class FriendsServiceTests
    {
        private const int InvalidId = 0;
        private const int NegativeId = -1;
        private FriendsService friendsService;
        private PlayerEntity requester;
        private PlayerEntity addressee;

        [SetUp]
        public void SetUp()
        {
            TestDatabase.CleanupTestData();
            friendsService = new FriendsService();
            requester = TestDataFactory.CreatePlayer();
            addressee = TestDataFactory.CreatePlayer();
        }

        [TearDown]
        public void TearDown()
        {
            TestDatabase.CleanupTestData();
        }

        [Test]
        public void TestSendFriendRequestSuccess()
        {
            string result = friendsService.SendFriendRequest(addressee.player_id, requester.player_id);

            Assert.That(result, Is.EqualTo(RepositoriesMessages.Success.ToString()));
        }

        [Test]
        public void TestSendFriendRequestToGuestReturnsError()
        {
            string guestName = TestDataFactory.CreateUniqueUsername();
            new PlayerService().CreateGuest(guestName);
            PlayerEntity guest = TestDatabase.GetPlayerByUsername(guestName);

            string result = friendsService.SendFriendRequest(guest.player_id, requester.player_id);

            Assert.That(result, Is.EqualTo(RepositoriesMessages.Error.ToString()));
        }

        [Test]
        public void TestSendFriendRequestDuplicateReturnsPending()
        {
            friendsService.SendFriendRequest(addressee.player_id, requester.player_id);

            string result = friendsService.SendFriendRequest(addressee.player_id, requester.player_id);

            Assert.That(result, Is.EqualTo(RepositoriesMessages.Pending.ToString()));
        }

        [Test]
        public void TestSendFriendRequestToSelfReturnsError()
        {
            string result = friendsService.SendFriendRequest(requester.player_id, requester.player_id);

            Assert.That(result, Is.EqualTo(RepositoriesMessages.Error.ToString()));
        }

        [Test]
        public void TestGetFriendRequestSuccessReturnsPendingRequest()
        {
            friendsService.SendFriendRequest(addressee.player_id, requester.player_id);

            Friendship result = friendsService.GetFriendRequest(addressee.player_id, requester.player_id);

            Assert.That(result.Status, Is.EqualTo(FriendshipStatus.Pending.ToString()));
        }

        [Test]
        public void TestGetFriendRequestNotFoundReturnsEmptyFriendship()
        {
            Friendship result = friendsService.GetFriendRequest(addressee.player_id, requester.player_id);

            Assert.That(result.FriendshipId, Is.EqualTo(0));
        }

        [Test]
        public void TestAcceptFriendRequestSuccess()
        {
            friendsService.SendFriendRequest(addressee.player_id, requester.player_id);
            Friendship request = friendsService.GetFriendRequest(addressee.player_id, requester.player_id);

            string result = friendsService.AcceptFriendRequest(request.FriendshipId);

            Assert.That(result, Is.EqualTo(RepositoriesMessages.Success.ToString()));
        }

        [Test]
        public void TestAcceptUnknownFriendRequestReturnsError()
        {
            string result = friendsService.AcceptFriendRequest(int.MaxValue);

            Assert.That(result, Is.EqualTo(RepositoriesMessages.Error.ToString()));
        }

        [Test]
        public void TestRejectFriendRequestSuccess()
        {
            friendsService.SendFriendRequest(addressee.player_id, requester.player_id);
            Friendship request = friendsService.GetFriendRequest(addressee.player_id, requester.player_id);

            string result = friendsService.RejectFriendRequest(request.FriendshipId);

            Assert.That(result, Is.EqualTo(RepositoriesMessages.Success.ToString()));
        }

        [Test]
        public void TestRejectUnknownFriendRequestReturnsError()
        {
            string result = friendsService.RejectFriendRequest(int.MaxValue);

            Assert.That(result, Is.EqualTo(RepositoriesMessages.Error.ToString()));
        }

        [Test]
        public void TestGetFriendRequestsReturnsPendingRequester()
        {
            friendsService.SendFriendRequest(addressee.player_id, requester.player_id);

            List<PlayerContract> result = friendsService.GetFriendRequests(addressee.player_id);

            Assert.That(result[0].Username, Is.EqualTo(requester.username));
        }

        [Test]
        public void TestGetFriendRequestsWithoutRequestsReturnsEmptyList()
        {
            List<PlayerContract> result = friendsService.GetFriendRequests(addressee.player_id);

            Assert.That(result, Is.Empty);
        }

        [Test]
        public void TestGetFriendshipsAfterAcceptReturnsFriend()
        {
            friendsService.SendFriendRequest(addressee.player_id, requester.player_id);
            Friendship request = friendsService.GetFriendRequest(addressee.player_id, requester.player_id);
            friendsService.AcceptFriendRequest(request.FriendshipId);

            List<PlayerContract> result = friendsService.GetFriendships(requester.player_id);

            Assert.That(result[0].Username, Is.EqualTo(addressee.username));
        }

        [Test]
        public void TestGetFriendshipsWithoutFriendsReturnsEmptyList()
        {
            List<PlayerContract> result = friendsService.GetFriendships(requester.player_id);

            Assert.That(result, Is.Empty);
        }

        [Test]
        public void TestGetFriendshipAfterAcceptReturnsAcceptedStatus()
        {
            friendsService.SendFriendRequest(addressee.player_id, requester.player_id);
            Friendship request = friendsService.GetFriendRequest(addressee.player_id, requester.player_id);
            friendsService.AcceptFriendRequest(request.FriendshipId);

            Friendship result = friendsService.GetFriendship(addressee.player_id, requester.player_id);

            Assert.That(result.Status, Is.EqualTo(FriendshipStatus.Accepted.ToString()));
        }

        [Test]
        public void TestGetPendingFriendshipReturnsEmptyFriendship()
        {
            friendsService.SendFriendRequest(addressee.player_id, requester.player_id);

            Friendship result = friendsService.GetFriendship(addressee.player_id, requester.player_id);

            Assert.That(result.FriendshipId, Is.EqualTo(0));
        }

        [Test]
        public void TestRemoveFriendshipSuccess()
        {
            friendsService.SendFriendRequest(addressee.player_id, requester.player_id);
            Friendship request = friendsService.GetFriendRequest(addressee.player_id, requester.player_id);
            friendsService.AcceptFriendRequest(request.FriendshipId);

            string result = friendsService.RemoveFriendship(addressee.username, requester.username);

            Assert.That(result, Is.EqualTo(RepositoriesMessages.Success.ToString()));
        }

        [Test]
        public void TestRemoveFriendshipUnknownUserReturnsPlayerNotFound()
        {
            string result = friendsService.RemoveFriendship(
                TestDataFactory.CreateUniqueUsername(),
                requester.username);

            Assert.That(result, Is.EqualTo(RepositoriesMessages.PlayerNotFound.ToString()));
        }

        [Test]
        public void TestRemoveFriendshipWithoutAcceptedFriendshipReturnsError()
        {
            string result = friendsService.RemoveFriendship(addressee.username, requester.username);

            Assert.That(result, Is.EqualTo(RepositoriesMessages.Error.ToString()));
        }

        [Test]
        public void TestSendFriendRequestZeroAddresseeIdReturnsError()
        {
            string result = friendsService.SendFriendRequest(InvalidId, requester.player_id);

            Assert.That(result, Is.EqualTo(RepositoriesMessages.Error.ToString()));
        }

        [Test]
        public void TestSendFriendRequestNegativeRequesterIdReturnsError()
        {
            string result = friendsService.SendFriendRequest(addressee.player_id, NegativeId);

            Assert.That(result, Is.EqualTo(RepositoriesMessages.Error.ToString()));
        }

        [Test]
        public void TestAcceptFriendRequestZeroIdReturnsError()
        {
            string result = friendsService.AcceptFriendRequest(InvalidId);

            Assert.That(result, Is.EqualTo(RepositoriesMessages.Error.ToString()));
        }

        [Test]
        public void TestRejectFriendRequestNegativeIdReturnsError()
        {
            string result = friendsService.RejectFriendRequest(NegativeId);

            Assert.That(result, Is.EqualTo(RepositoriesMessages.Error.ToString()));
        }

        [Test]
        public void TestGetFriendRequestZeroIdReturnsEmptyFriendship()
        {
            Friendship result = friendsService.GetFriendRequest(InvalidId, requester.player_id);

            Assert.That(result.FriendshipId, Is.EqualTo(0));
        }

        [Test]
        public void TestGetFriendshipsZeroIdReturnsEmptyList()
        {
            List<PlayerContract> result = friendsService.GetFriendships(InvalidId);

            Assert.That(result, Is.Empty);
        }

        [Test]
        public void TestRemoveFriendshipNullAddresseeThrowsArgumentNull()
        {
            Assert.Throws<ArgumentNullException>(
                () => friendsService.RemoveFriendship(null, requester.username));
        }

        [Test]
        public void TestRemoveFriendshipNullRequesterThrowsArgumentNull()
        {
            Assert.Throws<ArgumentNullException>(
                () => friendsService.RemoveFriendship(addressee.username, null));
        }

        [Test]
        public void TestAcceptFriendRequestTwiceReturnsError()
        {
            friendsService.SendFriendRequest(addressee.player_id, requester.player_id);
            int requestId = PendingRequestId();
            friendsService.AcceptFriendRequest(requestId);

            string result = friendsService.AcceptFriendRequest(requestId);

            Assert.That(result, Is.EqualTo(RepositoriesMessages.Error.ToString()));
        }

        [Test]
        public void TestAcceptFriendRequestTwiceKeepsSingleFriend()
        {
            friendsService.SendFriendRequest(addressee.player_id, requester.player_id);
            int requestId = PendingRequestId();
            friendsService.AcceptFriendRequest(requestId);

            friendsService.AcceptFriendRequest(requestId);

            Assert.That(friendsService.GetFriendships(requester.player_id).Count, Is.EqualTo(1));
        }

        [Test]
        public void TestRejectFriendRequestRemovesItFromRequests()
        {
            friendsService.SendFriendRequest(addressee.player_id, requester.player_id);
            friendsService.RejectFriendRequest(PendingRequestId());

            List<PlayerContract> result = friendsService.GetFriendRequests(addressee.player_id);

            Assert.That(result, Is.Empty);
        }

        [Test]
        public void TestRejectFriendRequestDoesNotCreateFriendship()
        {
            friendsService.SendFriendRequest(addressee.player_id, requester.player_id);
            friendsService.RejectFriendRequest(PendingRequestId());

            List<PlayerContract> result = friendsService.GetFriendships(requester.player_id);

            Assert.That(result, Is.Empty);
        }

        [Test]
        public void TestSendFriendRequestDoesNotCreateFriendship()
        {
            friendsService.SendFriendRequest(addressee.player_id, requester.player_id);

            List<PlayerContract> result = friendsService.GetFriendships(requester.player_id);

            Assert.That(result, Is.Empty);
        }

        [Test]
        public void TestRemoveFriendshipRemovesFriendFromList()
        {
            AcceptPendingRequest();
            friendsService.RemoveFriendship(addressee.username, requester.username);

            List<PlayerContract> result = friendsService.GetFriendships(requester.player_id);

            Assert.That(result, Is.Empty);
        }

        [Test]
        public void TestGetAllFriendshipsAndRequestsIncludesPendingRequest()
        {
            friendsService.SendFriendRequest(addressee.player_id, requester.player_id);

            List<Friendship> result = friendsService.GetAllFriendshipsAndRequests(addressee.player_id);

            Assert.That(result.Exists(item => item.Status == FriendshipStatus.Pending.ToString()), Is.True);
        }

        [Test]
        public void TestGetAllFriendshipsAndRequestsWithoutRecordsReturnsEmptyList()
        {
            List<Friendship> result = friendsService.GetAllFriendshipsAndRequests(addressee.player_id);

            Assert.That(result, Is.Empty);
        }

        private void AcceptPendingRequest()
        {
            friendsService.SendFriendRequest(addressee.player_id, requester.player_id);
            friendsService.AcceptFriendRequest(PendingRequestId());
        }

        private int PendingRequestId()
        {
            return friendsService.GetFriendRequest(addressee.player_id, requester.player_id).FriendshipId;
        }
    }
}
