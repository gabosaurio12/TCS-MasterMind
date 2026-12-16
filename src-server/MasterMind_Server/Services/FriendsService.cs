using System;
using log4net;
using MasterMind_Server.Contracts;
using MasterMind_Server.Exceptions;
using MasterMind_Server.Repositories;
using MasterMind_Server.Services.ErrorHelpers;
using MasterMind_Server.Repositories.Enums;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data.Entity.Core;
using System.ServiceModel;

namespace MasterMind_Server.Services
{
    internal class FriendsService : IFriendsService
    {
        private const int MinimumValidId = 1;
        private static readonly ILog logger = LogManager.GetLogger(typeof(FriendsService));

        private static readonly ConcurrentDictionary<string, IFriendsCallbackService> friendsClientsByModal =
            new ConcurrentDictionary<string, IFriendsCallbackService>();

        private readonly FriendsRepository friendsRepository = new FriendsRepository();
        private readonly PlayerRepository playerRepository = new PlayerRepository();

        public string AcceptFriendRequest(int requestId)
        {
            if (!IsValidId(requestId))
            {
                return RepositoriesMessages.Error.ToString();
            }

            try
            {
                var result = friendsRepository.AcceptFriendRequest(requestId);

                if (IsSuccess(result))
                {
                    NotifyRequesterOf(requestId);
                }

                return result;
            }
            catch (EntityException ex)
            {
                logger.Error(ex);
                throw BuildDatabaseFault(ex);
            }
            catch (InvalidOperationException ex) when (DbFaultClassifier.IsCatalogError(ex))
            {
                logger.Error(ex);
                throw BuildDatabaseFault(ex);
            }
        }

        private void NotifyRequesterOf(int requestId)
        {
            try
            {
                var requesterUsername = friendsRepository.GetRequesterUsernameByRequestId(requestId);
                NotifyFriendshipStatusChanged(requesterUsername);
            }
            catch (EntityException ex)
            {
                logger.Warn("The requester of an accepted request could not be looked up.", ex);
            }
        }

        private static bool IsSuccess(string result)
        {
            return RepositoriesMessages.Success.ToString().Equals(result, StringComparison.OrdinalIgnoreCase);
        }

        private static void NotifyFriendshipStatusChanged(string username)
        {
            if (string.IsNullOrEmpty(username) || !friendsClientsByModal.TryGetValue(username, out var callback))
            {
                return;
            }

            try
            {
                callback.OnFriendshipStatusChanged();
            }
            catch (Exception ex) when (ex is CommunicationException || ex is TimeoutException
                || ex is ObjectDisposedException)
            {
                logger.WarnFormat("Callback for {0} failed: {1}", username, ex.Message);
                RemoveSubscription(username, callback);
            }
        }

        private static void RemoveSubscription(string username, IFriendsCallbackService callback)
        {
            ((ICollection<KeyValuePair<string, IFriendsCallbackService>>)friendsClientsByModal)
                .Remove(new KeyValuePair<string, IFriendsCallbackService>(username, callback));
        }

        public void Subscribe(string username)
        {
            RequireUsername(username);
            var callback = OperationContext.Current?.GetCallbackChannel<IFriendsCallbackService>();
            if (callback == null)
            {
                return;
            }

            friendsClientsByModal[username] = callback;
            var channel = OperationContext.Current.Channel;
            channel.Closed += (sender, e) => RemoveSubscription(username, callback);
            channel.Faulted += (sender, e) => RemoveSubscription(username, callback);
        }

        public void Unsubscribe(string username)
        {
            RequireUsername(username);
            var callback = OperationContext.Current?.GetCallbackChannel<IFriendsCallbackService>();
            if (callback != null)
            {
                RemoveSubscription(username, callback);
            }
        }

        private static void RequireUsername(string username)
        {
            if (username == null)
            {
                throw new ArgumentNullException(nameof(username));
            }
            if (string.IsNullOrWhiteSpace(username))
            {
                throw new ArgumentException("Username cannot be blank.");
            }
        }

        public Friendship GetFriendRequest(int addresseeId, int requesterId)
        {
            try
            {
                return friendsRepository.GetFriendRequest(addresseeId, requesterId);
            }
            catch (EntityException ex)
            {
                logger.Error(ex);
                throw BuildDatabaseFault(ex);
            }
            catch (InvalidOperationException ex) when (DbFaultClassifier.IsCatalogError(ex))
            {
                logger.Error(ex);
                throw BuildDatabaseFault(ex);
            }
        }

        public List<Player> GetFriendRequests(int playerId)
        {
            try
            {
                return friendsRepository.GetFriendRequests(playerId);
            }
            catch (EntityException ex)
            {
                logger.Error(ex);
                throw BuildDatabaseFault(ex);
            }
            catch (InvalidOperationException ex) when (DbFaultClassifier.IsCatalogError(ex))
            {
                logger.Error(ex);
                throw BuildDatabaseFault(ex);
            }
        }

        public Friendship GetFriendship(int addresseeId, int requesterId)
        {
            try
            {
                return friendsRepository.GetFriendship(addresseeId, requesterId);
            }
            catch (EntityException ex)
            {
                logger.Error(ex);
                throw BuildDatabaseFault(ex);
            }
            catch (InvalidOperationException ex) when (DbFaultClassifier.IsCatalogError(ex))
            {
                logger.Error(ex);
                throw BuildDatabaseFault(ex);
            }
        }

        public List<Player> GetFriendships(int playerId)
        {
            try
            {
                return friendsRepository.GetFriendships(playerId);
            }
            catch (EntityException ex)
            {
                logger.Error(ex);
                throw BuildDatabaseFault(ex);
            }
            catch (InvalidOperationException ex) when (DbFaultClassifier.IsCatalogError(ex))
            {
                logger.Error(ex);
                throw BuildDatabaseFault(ex);
            }
        }

        public string RejectFriendRequest(int requestId)
        {
            if (!IsValidId(requestId))
            {
                return RepositoriesMessages.Error.ToString();
            }

            try
            {
                return friendsRepository.RejectFriendRequest(requestId);
            }
            catch (EntityException ex)
            {
                logger.Error(ex);
                throw BuildDatabaseFault(ex);
            }
            catch (InvalidOperationException ex) when (DbFaultClassifier.IsCatalogError(ex))
            {
                logger.Error(ex);
                throw BuildDatabaseFault(ex);
            }
        }

        public string RemoveFriendship(string addresseeUsername, string requesterUsername)
        {
            RequireNotNull(addresseeUsername, nameof(addresseeUsername));
            RequireNotNull(requesterUsername, nameof(requesterUsername));
            try
            {
                var result = friendsRepository.RemoveFriendship(addresseeUsername, requesterUsername);

                if (IsSuccess(result))
                {
                    NotifyFriendshipStatusChanged(addresseeUsername);
                }

                return result;
            }
            catch (EntityException ex)
            {
                logger.Error(ex);
                throw BuildDatabaseFault(ex);
            }
            catch (InvalidOperationException ex) when (DbFaultClassifier.IsCatalogError(ex))
            {
                logger.Error(ex);
                throw BuildDatabaseFault(ex);
            }
        }

        public string SendFriendRequest(int addresseeId, int requesterId)
        {
            if (!IsValidId(addresseeId) || !IsValidId(requesterId))
            {
                return RepositoriesMessages.Error.ToString();
            }

            try
            {
                var result = friendsRepository.SendFriendRequest(addresseeId, requesterId);

                if (IsSuccess(result))
                {
                    NotifyAddresseeOf(addresseeId);
                }

                return result;
            }
            catch (EntityException ex)
            {
                logger.Error(ex);
                throw BuildDatabaseFault(ex);
            }
            catch (InvalidOperationException ex) when (DbFaultClassifier.IsCatalogError(ex))
            {
                logger.Error(ex);
                throw BuildDatabaseFault(ex);
            }
        }

        private void NotifyAddresseeOf(int addresseeId)
        {
            try
            {
                NotifyFriendshipStatusChanged(playerRepository.GetPlayerById(addresseeId)?.username);
            }
            catch (EntityException ex)
            {
                logger.Warn("The addressee of a saved friend request could not be looked up.", ex);
            }
        }

        public List<Friendship> GetAllFriendshipsAndRequests(int playerId)
        {
            try
            {
                return friendsRepository.GetAllFriendshipsAndRequests(playerId);
            }
            catch (EntityException ex)
            {
                logger.Error(ex);
                throw BuildDatabaseFault(ex);
            }
            catch (InvalidOperationException ex) when (DbFaultClassifier.IsCatalogError(ex))
            {
                logger.Error(ex);
                throw BuildDatabaseFault(ex);
            }
        }

        private static bool IsValidId(int id)
        {
            return id >= MinimumValidId;
        }

        private static void RequireNotNull(string argument, string paramName)
        {
            if (argument == null)
            {
                throw new ArgumentNullException(paramName);
            }
        }

        private static FaultException<ErrorMessage> BuildDatabaseFault(Exception ex)
        {
            return new FaultException<ErrorMessage>(
                new ErrorMessage { Message = DbFaultClassifier.Classify(ex).ToString() });
        }
    }
}
