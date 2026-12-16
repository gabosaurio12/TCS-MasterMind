using log4net;
using MasterMind_Client.MatchService;
using MasterMind_Client.ServerEndpoints;
using System;
using System.ServiceModel;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;

namespace MasterMind_Client.ViewModels.Pages.MatchPages.MatchHelpers
{
    public class MatchConnectionGuard
    {
        private const int UnsubscribeLimitMilliseconds = 3000;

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

        public static bool IsConnectionFailure(Exception exception)
        {
            return exception is CommunicationException || exception is TimeoutException;
        }

        public void NotifyConnectionFailure(Exception exception)
        {
            logger.WarnFormat("A match operation failed with {0}.", exception.GetType().Name);
            QueueReconnect();
        }

        public async Task UnsubscribeAsync(string username)
        {
            Task call = Client.UnsubscribeAsync(username);
            if (await Task.WhenAny(call, Task.Delay(UnsubscribeLimitMilliseconds, CancellationToken.None)) != call)
            {
                logger.Warn("The match unsubscribe did not finish in time; aborting the channel.");
                Client.Abort();
                return;
            }

            try
            {
                await call;
            }
            catch (Exception exception) when (IsConnectionFailure(exception))
            {
                logger.Warn(exception);
            }
        }

        public void DisposeResourcesAfter(Task pending)
        {
            disposed = true;
            lifetime.Cancel();
            lifetime.Dispose();
            DetachChannelEvents(Client);
            MatchServiceClient client = Client;
            pending.ContinueWith(_ => CloseClient(client), TaskScheduler.Default);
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
            logger.Warn("The match WCF channel was closed or faulted.");
            QueueReconnect();
        }

        private void QueueReconnect()
        {
            Application.Current?.Dispatcher.BeginInvoke(
                DispatcherPriority.Normal,
                new Action(BeginReconnect));
        }

        private void BeginReconnect()
        {
            if (disposed || isReconnecting)
            {
                return;
            }

            isReconnecting = true;
            listener.OnReconnectingChanged(true);

            Application.Current?.Dispatcher.BeginInvoke(
                DispatcherPriority.Background,
                new Action(async () => await ReconnectAsync()));
        }

        private async Task ReconnectAsync()
        {
            if (disposed)
            {
                return;
            }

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
            catch (Exception exception) when (IsConnectionFailure(exception))
            {
                logger.Warn(exception);
                client.Abort();
            }
        }
    }
}
