using log4net;
using MasterMind_Client.MatchService;
using MasterMind_Client.ServerEndpoints;
using System;
using System.ServiceModel;
using System.Threading;
using System.Threading.Tasks;

namespace MasterMind_Client.ViewModels.Pages.MatchPages.MatchHelpers
{
    public class MatchReconnector
    {
        private const int ReconnectWindowMilliseconds = 10000;
        private const int RetryIntervalMilliseconds = 1000;

        private static readonly ILog logger = LogManager.GetLogger(typeof(MatchReconnector));

        private readonly MatchCallbackHandler callbackHandler;

        public MatchReconnector(MatchCallbackHandler callbackHandler)
        {
            this.callbackHandler = callbackHandler;
        }

        public async Task<MatchSession> ReconnectAsync(string username, CancellationToken cancellation)
        {
            using (var window = CancellationTokenSource.CreateLinkedTokenSource(cancellation))
            {
                window.CancelAfter(ReconnectWindowMilliseconds);
                return await RetryUntilConnectedAsync(username, window.Token);
            }
        }

        private async Task<MatchSession> RetryUntilConnectedAsync(string username, CancellationToken token)
        {
            try
            {
                while (true)
                {
                    await Task.Delay(RetryIntervalMilliseconds, token);
                    var session = await TryConnectAsync(username, token);
                    if (session != null)
                    {
                        return session;
                    }

                    logger.Warn("Reconnection attempt failed.");
                }
            }
            catch (OperationCanceledException ex)
            {
                logger.Warn("Reconnection window closed without a session.", ex);
                return null;
            }
        }

        private async Task<MatchSession> TryConnectAsync(string username, CancellationToken token)
        {
            var client = ServiceClientFactory.CreateMatchClient(new InstanceContext(callbackHandler));
            using (token.Register(client.Abort))
            {
                try
                {
                    await client.SubscribeAsync(username);
                    var snapshot = await client.GetMatchSnapshotAsync(username);
                    return new MatchSession(client, snapshot);
                }
                catch (FaultException faultException)
                {
                    logger.Warn(faultException);
                }
                catch (CommunicationException communicationException)
                {
                    logger.Warn(communicationException);
                }
                catch (TimeoutException timeoutException)
                {
                    logger.Warn(timeoutException);
                }
            }

            client.Abort();
            return null;
        }
    }
}
