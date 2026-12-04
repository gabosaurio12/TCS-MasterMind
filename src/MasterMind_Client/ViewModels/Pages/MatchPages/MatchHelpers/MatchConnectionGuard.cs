using log4net;
using MasterMind_Client.MatchService;
using MasterMind_Client.ServerEndpoints;
using System;
using System.ServiceModel;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

namespace MasterMind_Client.ViewModels.Pages.MatchPages.MatchHelpers
{
    public class MatchConnectionGuard : IDisposable
    {
        private static readonly ILog logger = LogManager.GetLogger(typeof(MatchConnectionGuard));

        private readonly MatchReconnector reconnector;
        private readonly string username;
        private readonly IListener listener;
        private readonly CancellationTokenSource lifetime = new CancellationTokenSource();
        private bool isReconnecting;
        private bool disposed;

        public interface IListener
        {
            void OnReconnectingChanged(bool isReconnecting);

            Task OnReconnected(MatchSession session);

            void OnConnectionLost();
        }

        public MatchServiceClient Client { get; private set; }

        public MatchConnectionGuard(MatchCallbackHandler callbackHandler, string username, IListener listener)
        {
            this.username = username;
            this.listener = listener;
            reconnector = new MatchReconnector(callbackHandler);
            Client = ServiceClientFactory.CreateMatchClient(new InstanceContext(callbackHandler));
            AttachChannelEvents(Client);
        }

        public void Dispose()
        {
            disposed = true;
            lifetime.Cancel();
            lifetime.Dispose();
            DetachChannelEvents(Client);
            CloseClient(Client);
        }

        private void AttachChannelEvents(MatchServiceClient client)
        {
            client.InnerChannel.Faulted += OnChannelLost;
            client.InnerChannel.Closed += OnChannelLost;
        }

        private void DetachChannelEvents(MatchServiceClient client)
        {
            client.InnerChannel.Faulted -= OnChannelLost;
            client.InnerChannel.Closed -= OnChannelLost;
        }

        private void OnChannelLost(object sender, EventArgs e)
        {
            Application.Current?.Dispatcher.BeginInvoke((Action)(async () => await ReconnectAsync()));
        }

        private async Task ReconnectAsync()
        {
            if (disposed || isReconnecting)
            {
                return;
            }

            isReconnecting = true;
            listener.OnReconnectingChanged(true);
            DetachChannelEvents(Client);
            Client.Abort();
            MatchSession session = await reconnector.ReconnectAsync(username, lifetime.Token);
            isReconnecting = false;
            if (disposed)
            {
                session?.Client.Abort();
                return;
            }

            listener.OnReconnectingChanged(false);
            if (session == null)
            {
                listener.OnConnectionLost();
                return;
            }

            Client = session.Client;
            AttachChannelEvents(Client);
            await listener.OnReconnected(session);
        }

        private static void CloseClient(ICommunicationObject client)
        {
            try
            {
                client.Close();
            }
            catch (CommunicationException communicationException)
            {
                logger.Warn(communicationException);
                client.Abort();
            }
            catch (TimeoutException timeoutException)
            {
                logger.Warn(timeoutException);
                client.Abort();
            }
        }
    }
}
