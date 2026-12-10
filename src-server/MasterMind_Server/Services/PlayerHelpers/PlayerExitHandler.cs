using log4net;
using MasterMind_Server.Contracts;
using MasterMind_Server.Repositories;
using MasterMind_Server.Repositories.ClassHelpers;
using MasterMind_Server.Repositories.Enums;
using MasterMind_Server.Services.MatchHelpers;

namespace MasterMind_Server.Services.PlayerHelpers
{
    internal class PlayerExitHandler
    {
        private static readonly ILog logger = LogManager.GetLogger(typeof(PlayerExitHandler));

        private readonly PlayerRepository playerRepository = new PlayerRepository();
        private readonly MatchRepository matchRepository = new MatchRepository();
        private readonly RoomRepository roomRepository = new RoomRepository();
        private readonly MatchRoundCoordinator coordinator = new MatchRoundCoordinator();

        public void LeaveRoom(string username)
        {
            MatchParticipation participation;
            if (matchRepository.TryGetParticipation(username, out participation))
            {
                AbandonMatch(participation, username);
                LeaveRoomAndForget(participation.RoomId, username);
            }
        }

        public void LeaveAfterConnectionLost(string username)
        {
            MatchParticipation participation;
            if (matchRepository.TryGetParticipation(username, out participation))
            {
                coordinator.CancelForLostConnection(participation, username);
                LeaveRoomAndForget(participation.RoomId, username);
            }
        }

        public void HandleLostConnection(string username)
        {
            if (playerRepository.IsGuest(username))
            {
                return;
            }

            logger.WarnFormat("The connection of {0} was lost. Leaving the room and going offline.", username);
            LeaveAfterConnectionLost(username);
            playerRepository.UpdateOnlineStatus(playerRepository.GetPlayerByUsername(username).player_id, false);
        }

        private void LeaveRoomAndForget(int roomId, string username)
        {
            EscapeFromRoom(roomId, username);
            MatchCallbackRegistry.Remove(username);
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
