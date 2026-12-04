using MasterMind_Client.LobbyService;
using System.ServiceModel;

namespace MasterMind_Client.ViewModels.Pages.MatchPages.MatchHelpers
{
    [CallbackBehavior(UseSynchronizationContext = false)]
    internal class NoOpLobbyCallback : ILobbyServiceCallback
    {
        public void OnMessageReceivedCallback(ChatMessage message)
        {
        }

        public void OnChangePlayerStatusCallback(PlayerStatus status)
        {
        }
    }
}
