using MasterMind_Server.Data;
using MasterMind_Server.Repositories.ClassHelpers;
using MasterMind_Server.Repositories.Dtos;
using MasterMind_Server.Repositories.Enums;
using MasterMind_Server.Repositories.Interfaces;
using MasterMind_Server.Services.ErrorHelpers;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using System.Linq;

namespace MasterMind_Server.Repositories
{
    internal class PlayerRepository : IPlayerRepository
    {
        internal const byte OnlineValue = 1;
        private const byte OfflineValue = 0;
        private const int NoReasonId = 0;

        private readonly MasterMindEntities Context = new MasterMindEntities(true);

        public string CreatePlayer(Player player)
        {
            var validationResult = ValidateData(player);

            if (validationResult.Equals(RepositoriesMessages.ValidInfo.ToString()))
            {
                player.password = BCrypt.Net.BCrypt.HashPassword(player.password);

                Context.Player.Add(player);
                try
                {
                    Context.SaveChanges();
                }
                catch (DbUpdateException ex) when (DbFaultClassifier.IsUniqueViolation(ex))
                {
                    Context.Entry(player).State = EntityState.Detached;
                    return ValidateData(player);
                }

                validationResult = RepositoriesMessages.Success.ToString();
            }

            return validationResult;
        }

        private string ValidateData(Player player)
        {
            if (Context.Player.Any(p => p.username == player.username))
            {
                return RepositoriesMessages.UsernameTaken.ToString();
            }
            if (Context.Player.Any(p => p.email == player.email))
            {
                return RepositoriesMessages.EmailTaken.ToString();
            }

            return RepositoriesMessages.ValidInfo.ToString();
        }

        private string ValidateUpdateData(Player player, int playerId)
        {
            if (Context.Player.Any(p => p.username == player.username && p.player_id != playerId))
            {
                return RepositoriesMessages.UsernameTaken.ToString();
            }
            if (Context.Player.Any(p => p.email == player.email && p.player_id != playerId))
            {
                return RepositoriesMessages.EmailTaken.ToString();
            }

            return RepositoriesMessages.ValidInfo.ToString();
        }

        public Player GetPlayerByUsername(string username)
        {
            return Context.Player.AsNoTracking().FirstOrDefault(p => p.username == username);
        }

        public Player GetPlayerById(int playerId)
        {
            return Context.Player.AsNoTracking().FirstOrDefault(p => p.player_id == playerId);
        }

        private Player FindTrackedPlayerByUsername(string username)
        {
            return Context.Player.FirstOrDefault(p => p.username == username);
        }

        private Player FindTrackedPlayerById(int playerId)
        {
            return Context.Player.FirstOrDefault(p => p.player_id == playerId);
        }

        public PlayerRecordsDto GetPlayerRecords(string username)
        {
            var player = GetPlayerByUsername(username);
            if (player != null)
            {
                var triesRecords = Context.PlayerTriesRecords
                    .Where(tr => tr.player_id == player.player_id && tr.tries_record.HasValue)
                    .OrderBy(gr => gr.rank)
                    .Select(gr => gr.tries_record.Value)
                    .ToArray();
                var timeTrialRecords = Context.PlayerTimeTrialRecords
                    .Where(gr => gr.player_id == player.player_id && gr.time_record.HasValue)
                    .OrderBy(gr => gr.rank)
                    .Select(gr => gr.time_record.Value)
                    .ToArray();

                return new PlayerRecordsDto
                {
                    PlayerUsername = player.username,
                    PlayerTriesRecords = triesRecords,
                    PlayerTimeTrialRecords = timeTrialRecords
                };
            }

            return null;
        }

        public string UpdatePlayer(Player player)
        {
            var formerPlayer = FindTrackedPlayerById(player.player_id);
            string validationResult;

            if (formerPlayer != null)
            {
                validationResult = ValidateUpdateData(player, formerPlayer.player_id);
                if (validationResult.Equals(RepositoriesMessages.ValidInfo.ToString()))
                {
                    formerPlayer.username = player.username;
                    formerPlayer.email = player.email;

                    Context.SaveChanges();
                    return RepositoriesMessages.Success.ToString();
                }
            }
            else
            {
                validationResult = RepositoriesMessages.PlayerNotFound.ToString();
            }

            return validationResult;
        }

        public string UpdatePassword(string username, string password)
        {
            var player = FindTrackedPlayerByUsername(username);
            if (player != null)
            {
                player.password = BCrypt.Net.BCrypt.HashPassword(password);

                Context.SaveChanges();

                return RepositoriesMessages.Success.ToString();
            }

            return RepositoriesMessages.PlayerNotFound.ToString();
        }

        public string UpdateAvatarPath(int playerId, string fileName)
        {
            var player = FindTrackedPlayerById(playerId);

            if (player == null)
            {
                return RepositoriesMessages.PlayerNotFound.ToString();
            }

            player.avatar_path = fileName;

            Context.SaveChanges();

            return RepositoriesMessages.Success.ToString();
        }

        public string UpdateOnlineStatus(int playerId, bool isOnline)
        {
            using (var context = new MasterMindEntities(true))
            using (var transaction = context.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                var player = context.Player.FirstOrDefault(p => p.player_id == playerId);

                if (player == null)
                {
                    return RepositoriesMessages.PlayerNotFound.ToString();
                }

                if (isOnline && player.is_online == OnlineValue)
                {
                    return RepositoriesMessages.PlayerAlreadyLoggedIn.ToString();
                }

                player.is_online = isOnline ? OnlineValue : OfflineValue;
                context.SaveChanges();
                transaction.Commit();

                return RepositoriesMessages.Success.ToString();
            }
        }

        public void ResetAllOnlineStatus()
        {
            using (var context = new MasterMindEntities(true))
            {
                var onlinePlayers = context.Player.Where(p => p.is_online == OnlineValue).ToList();

                foreach (var player in onlinePlayers)
                {
                    player.is_online = OfflineValue;
                }

                context.SaveChanges();
            }
        }

        public string CreateGuest(string username)
        {
            if (!GuestNamePolicy.IsValid(username))
            {
                return RepositoriesMessages.InvalidGuestName.ToString();
            }

            using (var context = new MasterMindEntities(true))
            using (var transaction = context.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                if (context.Player.Any(p => p.username == username))
                {
                    return RepositoriesMessages.UsernameTaken.ToString();
                }

                context.Player.Add(GuestNamePolicy.BuildGuest(username, OnlineValue));
                context.SaveChanges();
                transaction.Commit();

                return RepositoriesMessages.Success.ToString();
            }
        }

        public string DeleteGuest(int playerId)
        {
            using (var context = new MasterMindEntities(true))
            using (var transaction = context.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                var guest = context.Player.FirstOrDefault(p => p.player_id == playerId && p.is_guest);
                if (guest == null)
                {
                    return RepositoriesMessages.PlayerNotFound.ToString();
                }

                var reports = context.PlayerReport.Where(
                    r => r.reported_player_id == playerId || r.reported_by_player_id == playerId);
                context.PlayerReport.RemoveRange(reports);
                context.Player.Remove(guest);
                context.SaveChanges();
                transaction.Commit();

                return RepositoriesMessages.Success.ToString();
            }
        }

        public string DeletePlayer(int playerId, out string avatarPath)
        {
            avatarPath = null;

            using (var context = new MasterMindEntities(true))
            using (var transaction = context.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                var player = context.Player.FirstOrDefault(candidate => candidate.player_id == playerId);
                if (player == null || player.is_guest)
                {
                    return RepositoriesMessages.PlayerNotFound.ToString();
                }

                if (IsPlayerInRoom(context, playerId))
                {
                    return RepositoriesMessages.PlayerInRoom.ToString();
                }

                DeletePlayerDependencies(context, playerId);
                avatarPath = player.avatar_path;
                context.Player.Remove(player);
                context.SaveChanges();
                transaction.Commit();

                return RepositoriesMessages.Success.ToString();
            }
        }

        private static bool IsPlayerInRoom(MasterMindEntities context, int playerId)
        {
            return context.MatchRoom.Any(
                room => room.player_one_id == playerId || room.player_two_id == playerId);
        }

        private static void DeletePlayerDependencies(MasterMindEntities context, int playerId)
        {
            DeletePlayerAssociations(context, playerId);
            DeletePlayerRecords(context, playerId);
            DeletePlayerMatchHistory(context, playerId);
        }

        private static void DeletePlayerAssociations(MasterMindEntities context, int playerId)
        {
            context.VerificationCode.RemoveRange(
                context.VerificationCode.Where(code => code.player_id == playerId));
            context.Friendship.RemoveRange(context.Friendship.Where(friendship =>
                friendship.requester_id == playerId || friendship.addressee_id == playerId));
            context.GameInvitation.RemoveRange(context.GameInvitation.Where(invitation =>
                invitation.requester_id == playerId || invitation.addressee_id == playerId));
            context.PlayerReport.RemoveRange(context.PlayerReport.Where(report =>
                report.reported_player_id == playerId || report.reported_by_player_id == playerId));
        }

        private static void DeletePlayerRecords(MasterMindEntities context, int playerId)
        {
            context.PlayerTriesRecords.RemoveRange(
                context.PlayerTriesRecords.Where(record => record.player_id == playerId));
            context.PlayerTimeTrialRecords.RemoveRange(
                context.PlayerTimeTrialRecords.Where(record => record.player_id == playerId));
        }

        private static void DeletePlayerMatchHistory(MasterMindEntities context, int playerId)
        {
            var playerMatchIds = context.PlayerInMatch
                .Where(match => match.player_id == playerId)
                .Select(match => match.player_in_match_id)
                .ToList();
            context.MatchResults.RemoveRange(context.MatchResults.Where(result =>
                playerMatchIds.Contains(result.player_one_results_id)
                || playerMatchIds.Contains(result.player_two_results_id)));
            context.RoundsTimeResults.RemoveRange(context.RoundsTimeResults.Where(result =>
                playerMatchIds.Contains(result.player_in_match_id)));
            context.RoundsTriesResults.RemoveRange(context.RoundsTriesResults.Where(result =>
                playerMatchIds.Contains(result.player_in_match_id)));
            context.PlayerInMatch.RemoveRange(context.PlayerInMatch.Where(match => match.player_id == playerId));
        }

        public bool IsGuest(string username)
        {
            using (var context = new MasterMindEntities(true))
            {
                return context.Player.Any(p => p.username == username && p.is_guest);
            }
        }

        public string GetGuestUsername(int playerId)
        {
            using (var context = new MasterMindEntities(true))
            {
                return context.Player
                    .Where(p => p.player_id == playerId && p.is_guest)
                    .Select(p => p.username)
                    .FirstOrDefault();
            }
        }

        public List<int> GetOfflineGuestIds()
        {
            using (var context = new MasterMindEntities(true))
            {
                return context.Player
                    .Where(p => p.is_guest && p.is_online != OnlineValue)
                    .Select(p => p.player_id)
                    .ToList();
            }
        }

        public string ReportPlayer(ReportDto report)
        {
            var reportedPlayer = GetPlayerByUsername(report.ReportedPlayerUsername);
            var reportedByPlayer = GetPlayerByUsername(report.ReportedByPlayerUsername);

            if (reportedPlayer == null || reportedByPlayer == null)
            {
                return RepositoriesMessages.PlayerNotFound.ToString();
            }

            if (reportedPlayer.player_id == reportedByPlayer.player_id)
            {
                return RepositoriesMessages.SelfReport.ToString();
            }

            var reasonId = GetReportReasonId(report.Reason);

            if (reasonId == NoReasonId)
            {
                return RepositoriesMessages.InvalidReportReason.ToString();
            }

            return SaveReport(reportedPlayer.player_id, reportedByPlayer.player_id, reasonId);
        }

        private int GetReportReasonId(string reason)
        {
            if (!Enum.GetNames(typeof(ReportReason)).Contains(reason))
            {
                return NoReasonId;
            }

            var reasonEntity = Context.ReportReasonCatalog.FirstOrDefault(r => r.reason == reason);

            return reasonEntity?.report_reason_id ?? NoReasonId;
        }

        private void BlockIfLimitReached(int reportedPlayerId)
        {
            var reportedPlayer = Context.Player.First(p => p.player_id == reportedPlayerId);
            Context.Entry(reportedPlayer).Reload();
            ReportBlockPolicy.StartBlockIfLimitReached(Context, reportedPlayer);
        }

        private string SaveReport(int reportedPlayerId, int reportedByPlayerId, int reasonId)
        {
            using (var transaction = Context.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                var alreadyReported = Context.PlayerReport.Any(
                    r => r.reported_player_id == reportedPlayerId && r.reported_by_player_id == reportedByPlayerId
                    && r.reason_id == reasonId);

                if (alreadyReported)
                {
                    return RepositoriesMessages.AlreadyReported.ToString();
                }

                Context.PlayerReport.Add(new PlayerReport
                {
                    reported_player_id = reportedPlayerId,
                    reported_by_player_id = reportedByPlayerId,
                    reason_id = reasonId
                });
                Context.SaveChanges();
                BlockIfLimitReached(reportedPlayerId);
                transaction.Commit();

                return RepositoriesMessages.Success.ToString();
            }
        }
    }
}
