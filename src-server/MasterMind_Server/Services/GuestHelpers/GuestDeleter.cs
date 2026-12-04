using MasterMind_Server.Repositories;
using MasterMind_Server.Repositories.Enums;
using MasterMind_Server.Services.PlayerHelpers;

namespace MasterMind_Server.Services.GuestHelpers
{
    internal class GuestDeleter
    {
        private readonly PlayerRepository playerRepository = new PlayerRepository();
        private readonly PlayerExitHandler exitHandler = new PlayerExitHandler();

        public string Remove(int playerId)
        {
            var username = playerRepository.GetGuestUsername(playerId);
            if (username == null)
            {
                return RepositoriesMessages.PlayerNotFound.ToString();
            }

            exitHandler.LeaveRoom(username);

            return playerRepository.DeleteGuest(playerId);
        }

        public void PurgeOffline()
        {
            foreach (var guestId in playerRepository.GetOfflineGuestIds())
            {
                Remove(guestId);
            }
        }
    }
}
