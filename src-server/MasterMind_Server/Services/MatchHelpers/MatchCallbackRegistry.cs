using log4net;
using MasterMind_Server.Contracts;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.ServiceModel;
using System.Threading.Tasks;

namespace MasterMind_Server.Services.MatchHelpers
{
    internal static class MatchCallbackRegistry
    {
        private static readonly ILog logger = LogManager.GetLogger(typeof(MatchCallbackRegistry));
        private const int SendLimitMilliseconds = 3000;

        private static readonly ConcurrentDictionary<string, IMatchCallbackService> callbacksByUser =
            new ConcurrentDictionary<string, IMatchCallbackService>(StringComparer.OrdinalIgnoreCase);

        private static readonly ConcurrentDictionary<int, RoundState> roundsByRoom =
            new ConcurrentDictionary<int, RoundState>();

        private static readonly ConcurrentDictionary<int, MatchState> matchesByRoom =
            new ConcurrentDictionary<int, MatchState>();

        public static void Subscribe(string username, IMatchCallbackService callback)
        {
            callbacksByUser[username] = callback;
        }

        public static bool IsSubscribed(string username)
        {
            return callbacksByUser.ContainsKey(username);
        }

        public static bool Unsubscribe(string username, IMatchCallbackService callback)
        {
            return ((ICollection<KeyValuePair<string, IMatchCallbackService>>)callbacksByUser)
                .Remove(new KeyValuePair<string, IMatchCallbackService>(username, callback));
        }

        public static void Remove(string username)
        {
            IMatchCallbackService removedCallback;
            callbacksByUser.TryRemove(username, out removedCallback);
        }

        public static void StartMatch(int roomId)
        {
            matchesByRoom[roomId] = new MatchState();
        }

        public static IReadOnlyDictionary<string, int> ApplyRoundOutcome(int roomId, RoundResult result)
        {
            return matchesByRoom.GetOrAdd(roomId, key => new MatchState()).Apply(result);
        }

        public static void OpenRound(int roomId)
        {
            roundsByRoom[roomId] = new RoundState();
        }

        public static void RestoreMatch(int roomId, MatchState match)
        {
            matchesByRoom[roomId] = match;
        }

        public static void RestoreRound(int roomId, RoundState round)
        {
            roundsByRoom[roomId] = round;
        }

        public static MatchState GetMatch(int roomId)
        {
            MatchState match;
            return matchesByRoom.TryGetValue(roomId, out match) ? match : null;
        }

        public static RoundState GetRound(int roomId)
        {
            RoundState round;
            return roundsByRoom.TryGetValue(roomId, out round) ? round : null;
        }

        public static bool IsClockRunning(int roomId)
        {
            return GetRound(roomId)?.IsClockRunning ?? false;
        }

        public static int GetRemainingMs(int roomId)
        {
            return GetRound(roomId)?.GetRemainingMs() ?? 0;
        }

        public static bool TryStartClock(int roomId, string username, TimeSpan duration)
        {
            return GetRound(roomId)?.TryStartClock(username, duration) ?? false;
        }

        public static RoundResult SolveFirst(int roomId, OpponentProgress winner, string opponentUsername)
        {
            var round = GetRound(roomId);
            return round == null ? RoundState.CreatePendingResult() : round.SolveFirst(winner, opponentUsername);
        }

        public static RoundResult ExpireRound(int roomId, string firstUsername, string secondUsername)
        {
            var round = GetRound(roomId);
            return round == null ? RoundState.CreatePendingResult() : round.Expire(firstUsername, secondUsername);
        }

        public static bool TryAbandonRound(int roomId)
        {
            MatchRoundScheduler.Cancel(roomId);
            RoundState round;
            return roundsByRoom.TryRemove(roomId, out round) && !round.IsResolved;
        }

        public static bool TryCancelMatch(int roomId)
        {
            var round = GetRound(roomId);
            if (round == null || round.IsResolved)
            {
                return false;
            }

            MatchRoundScheduler.Cancel(roomId);
            roundsByRoom.TryRemove(roomId, out _);
            matchesByRoom.TryRemove(roomId, out _);
            return true;
        }

        public static int CountTry(int roomId, string username)
        {
            RoundState round;
            return roundsByRoom.TryGetValue(roomId, out round) ? round.CountTry(username) : 0;
        }

        public static RoundResult RecordFinish(int roomId, OpponentProgress progress)
        {
            RoundState round;
            return roundsByRoom.TryGetValue(roomId, out round) ? round.Finish(progress) : RoundState.CreatePendingResult();
        }

        public static void Notify(string username, Action<IMatchCallbackService> notify)
        {
            IMatchCallbackService callback;
            if (string.IsNullOrWhiteSpace(username) || !callbacksByUser.TryGetValue(username, out callback))
            {
                logger.WarnFormat("No match callback registered for {0}", username);
                return;
            }

            Task.Run(() => Send(username, callback, notify));
        }

        private static void Send(
            string username, IMatchCallbackService callback, Action<IMatchCallbackService> notify)
        {
            try
            {
                Task send = Task.Run(() => notify(callback));
                if (!send.Wait(SendLimitMilliseconds))
                {
                    AbortChannel(callback);
                    throw new TimeoutException("The match callback did not finish in time.");
                }
            }
            catch (AggregateException aggregate) when (IsSendFailure(aggregate.InnerException))
            {
                HandleSendFailure(username, callback, aggregate.InnerException);
            }
            catch (TimeoutException timeout)
            {
                HandleSendFailure(username, callback, timeout);
            }
        }

        private static bool IsSendFailure(Exception exception)
        {
            return exception is CommunicationException || exception is TimeoutException
                || exception is ObjectDisposedException;
        }

        private static void HandleSendFailure(string username, IMatchCallbackService callback, Exception exception)
        {
            logger.WarnFormat("Match callback for {0} failed: {1}", username, exception.Message);
            Unsubscribe(username, callback);
            MatchConnectionWatch.Start(username);
        }

        private static void AbortChannel(IMatchCallbackService callback)
        {
            (callback as ICommunicationObject)?.Abort();
        }
    }
}
