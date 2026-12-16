using log4net;
using MasterMind_Server.Contracts;
using MasterMind_Server.Repositories;
using MasterMind_Server.Repositories.ClassHelpers;
using MasterMind_Server.Repositories.Interfaces;
using System;
using System.Collections.Generic;
using System.Data.Entity.Core;
using System.Data.Entity.Infrastructure;
using System.Data.SqlClient;
using System.Linq;

namespace MasterMind_Server.Services.MatchHelpers
{
    internal class MatchRoundCoordinator
    {
        private static readonly ILog logger = LogManager.GetLogger(typeof(MatchRoundCoordinator));
        private readonly IMatchRepository matchRepository = new MatchRepository();
        private readonly IRecordsRepository recordsRepository;
        private readonly MatchRoundPersistence persistence = new MatchRoundPersistence();

        public MatchRoundCoordinator() : this(new RecordsRepository())
        {
        }

        internal MatchRoundCoordinator(IRecordsRepository recordsRepository)
        {
            this.recordsRepository = recordsRepository;
        }

        public void BeginMatch(int roomId)
        {
            MatchRoundScheduler.Cancel(roomId);
            MatchCallbackRegistry.StartMatch(roomId);
            MatchCallbackRegistry.OpenRound(roomId);
            persistence.Save(matchRepository.GetRoomInfo(roomId));
        }

        public void Resolve(MatchRoomInfo info, RoundResult result)
        {
            MatchRoundScheduler.Cancel(info.RoomId);
            RecordWinnerTime(info, result);
            var bestTries = MatchCallbackRegistry.ApplyRoundOutcome(info.RoomId, result);
            if (result.IsMatchOver)
            {
                FinishMatch(info, bestTries, result);
            }
            else
            {
                matchRepository.SaveSecretCode(info.RoomId, SecretCodeGenerator.Generate());
                MatchCallbackRegistry.OpenRound(info.RoomId);
                persistence.Save(info);
            }

            NotifyBoth(info, callback => callback.OnRoundResolvedCallback(result));
        }

        public void MarkReady(MatchRoomInfo info, string username)
        {
            var duration = TimeSpan.FromSeconds(info.RoundSeconds);
            if (!MatchCallbackRegistry.TryStartClock(info.RoomId, username, duration))
            {
                return;
            }

            MatchRoundScheduler.Start(info.RoomId, duration, ExpireRoom);
            persistence.Save(info);
            NotifyBoth(info, callback =>
                callback.OnTimeTrialStartedCallback(MatchCallbackRegistry.GetRemainingMs(info.RoomId)));
        }

        public void CancelForLostConnection(MatchParticipation participation, string lostUsername)
        {
            if (!MatchCallbackRegistry.TryCancelMatch(participation.RoomId))
            {
                return;
            }

            persistence.Delete(participation.RoomId);
            MatchCallbackRegistry.Notify(
                participation.OpponentUsername,
                callback => callback.OnOpponentConnectionLostCallback(lostUsername));
        }

        public static void ResumeClock(int roomId, DateTime deadlineUtc)
        {
            var remaining = deadlineUtc - DateTime.UtcNow;
            TimeSpan delay;
            if (remaining < TimeSpan.Zero)
            {
                delay = TimeSpan.Zero;
            }
            else
            {
                delay = remaining;
            }
            MatchRoundScheduler.Start(roomId, delay, ExpireRoom);
        }

        public void OnTimeExpired(int roomId)
        {
            try
            {
                var info = matchRepository.GetRoomInfo(roomId);
                var result = MatchCallbackRegistry.ExpireRound(roomId, info.PlayerOneUsername, info.PlayerTwoUsername);
                if (!RoundState.IsPending(result))
                {
                    Resolve(info, result);
                }
            }
            catch (InvalidOperationException ex)
            {
                logger.Warn(ex);
            }
            catch (EntityException ex)
            {
                logger.Error(ex);
            }
            catch (DbUpdateException ex)
            {
                logger.Error(ex);
            }
            catch (SqlException ex)
            {
                logger.Error(ex);
            }
        }

        private static void ExpireRoom(int roomId)
        {
            new MatchRoundCoordinator().OnTimeExpired(roomId);
        }

        private static void NotifyBoth(MatchRoomInfo info, Action<IMatchCallbackService> notify)
        {
            MatchCallbackRegistry.Notify(info.PlayerOneUsername, notify);
            MatchCallbackRegistry.Notify(info.PlayerTwoUsername, notify);
        }

        private static void RecordWinnerTime(MatchRoomInfo info, RoundResult result)
        {
            var round = MatchCallbackRegistry.GetRound(info.RoomId);
            if (info.IsTimeTrial && round != null && !string.IsNullOrEmpty(result.WinnerUsername))
            {
                MatchCallbackRegistry.GetMatch(info.RoomId)
                    ?.RecordWinnerSeconds(result.WinnerUsername, round.GetElapsedSeconds());
            }
        }

        private void FinishMatch(
            MatchRoomInfo info,
            IReadOnlyDictionary<string, int> bestTries,
            RoundResult result)
        {
            persistence.Delete(info.RoomId);
            MatchState match = MatchCallbackRegistry.GetMatch(info.RoomId);
            IReadOnlyDictionary<string, PersonalRecordStatus> statuses;
            if (match?.WasRestored == true)
            {
                statuses = BuildNotSavedRecordStatuses(info);
            }
            else if (info.IsTimeTrial)
            {
                statuses = SaveRecords(match?.GetBestSeconds(), recordsRepository.SaveTimeRecords);
            }
            else
            {
                statuses = SaveRecords(bestTries, recordsRepository.SaveTriesRecords);
            }

            match?.SetPersonalRecordStatuses(statuses);
            SetResultRecordStatuses(result, match);
        }

        private static void SetResultRecordStatuses(RoundResult result, MatchState match)
        {
            foreach (PlayerScore score in result.Scores)
            {
                score.PersonalRecordStatus = match?.GetPersonalRecordStatus(score.Username)
                    ?? PersonalRecordStatus.Unknown;
            }
        }

        private static IReadOnlyDictionary<string, PersonalRecordStatus> BuildNotSavedRecordStatuses(
            MatchRoomInfo info)
        {
            return new Dictionary<string, PersonalRecordStatus>(StringComparer.OrdinalIgnoreCase)
            {
                [info.PlayerOneUsername] = PersonalRecordStatus.NotSaved,
                [info.PlayerTwoUsername] = PersonalRecordStatus.NotSaved
            };
        }

        private static IReadOnlyDictionary<string, PersonalRecordStatus> SaveRecords(
            IReadOnlyDictionary<string, int> records,
            Func<IReadOnlyDictionary<string, int>, IReadOnlyCollection<string>> saveRecords)
        {
            records = records ?? new Dictionary<string, int>();
            try
            {
                IReadOnlyCollection<string> savedUsernames = saveRecords(records);
                return BuildRecordStatuses(records, savedUsernames);
            }
            catch (EntityException ex)
            {
                logger.Error(ex);
                return BuildFailedRecordStatuses(records);
            }
            catch (DbUpdateException ex)
            {
                logger.Error(ex);
                return BuildFailedRecordStatuses(records);
            }
            catch (SqlException ex)
            {
                logger.Error(ex);
                return BuildFailedRecordStatuses(records);
            }
        }

        private static IReadOnlyDictionary<string, PersonalRecordStatus> BuildRecordStatuses(
            IReadOnlyDictionary<string, int> records,
            IReadOnlyCollection<string> savedUsernames)
        {
            var statuses = new Dictionary<string, PersonalRecordStatus>(StringComparer.OrdinalIgnoreCase);
            foreach (string username in records.Keys)
            {
                statuses[username] = savedUsernames.Contains(username, StringComparer.OrdinalIgnoreCase)
                    ? PersonalRecordStatus.Saved
                    : PersonalRecordStatus.NotApplicable;
            }

            return statuses;
        }

        private static IReadOnlyDictionary<string, PersonalRecordStatus> BuildFailedRecordStatuses(
            IReadOnlyDictionary<string, int> records)
        {
            var statuses = new Dictionary<string, PersonalRecordStatus>(StringComparer.OrdinalIgnoreCase);
            foreach (string username in records.Keys)
            {
                statuses[username] = PersonalRecordStatus.SaveFailed;
            }

            return statuses;
        }
    }
}
