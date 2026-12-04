using log4net;
using MasterMind_Server.Contracts;
using MasterMind_Server.Repositories;
using MasterMind_Server.Repositories.ClassHelpers;
using MasterMind_Server.Repositories.Enums;
using MasterMind_Server.Services.MatchHelpers;
using System;

namespace MasterMind_Server.Services.PlayerHelpers
{
    internal class PlayerExitHandler
    {
        private static readonly ILog logger = LogManager.GetLogger(typeof(PlayerExitHandler));

        private readonly PlayerRepository playerRepository = new PlayerRepository();
        private readonly MatchRepository matchRepository = new MatchRepository();
        private readonly RoomRepository roomRepository = new RoomRepository();

        public void LeaveRoom(string username)
        {
            MatchParticipation participation;
            if (TryGetParticipation(username, out participation))
            {
                AbandonMatch(participation, username);
                EscapeFromRoom(participation.RoomId, username);
                MatchCallbackRegistry.Remove(username);
            }
        }

        public void HandleLostConnection(string username)
        {
            MatchParticipation participation;
            if (playerRepository.IsGuest(username) || !TryGetParticipation(username, out participation))
            {
                return;
            }

            logger.WarnFormat("The connection of {0} was lost while in a room. Leaving the room.", username);
            LeaveRoom(username);
            playerRepository.UpdateOnlineStatus(playerRepository.GetPlayerByUsername(username).player_id, false);
        }

        private bool TryGetParticipation(string username, out MatchParticipation participation)
        {
            try
            {
                participation = matchRepository.GetParticipation(username);
                return true;
            }
            catch (InvalidOperationException ex)
            {
                logger.Debug($"The player {username} is not in a room.", ex);
                participation = null;
                return false;
            }
        }

        private static void AbandonMatch(MatchParticipation participation, string username)
        {
            if (MatchCallbackRegistry.TryAbandonRound(participation.RoomId))
            {
                new MatchRoundPersistence().Delete(participation.RoomId);
                MatchCallbackRegistry.Notify(
                    participation.OpponentUsername, callback => callback.OnOpponentAbandonedCallback(username));
            }
        }

        private void EscapeFromRoom(int roomId, string username)
        {
            var status = new PlayerStatus
            {
                RoomId = roomId,
                Username = username,
                Status = PlayerPossibleStatus.Escaped.ToString()
            };

            var result = roomRepository.ChangePlayerStatus(status);
            if (result.Status == RoomResult.Success.ToString())
            {
                LobbyService.NotifyStatusChanges(status, result);
            }
        }
    }
}
