using log4net;
using MasterMind_Server.Data;
using MasterMind_Server.Repositories;
using System;
using System.Collections.Generic;
using System.Data.Entity.Infrastructure;
using System.Linq;

namespace MasterMind_Server.Tests.TestSupport
{
    internal static class TestDatabase
    {
        private const string TestPrefix = "servertest_";

        private static readonly ILog logger = LogManager.GetLogger(typeof(TestDatabase));

        public static void CleanupTestData()
        {
            using (var context = new MasterMindEntities(true))
            using (var transaction = context.Database.BeginTransaction())
            {
                try
                {
                    DeleteTestData(context);
                    transaction.Commit();
                }
                catch (DbUpdateException ex)
                {
                    transaction.Rollback();
                    logger.Error("Failed to execute test database cleanup.", ex);
                    throw;
                }
                catch (InvalidOperationException ex)
                {
                    transaction.Rollback();
                    logger.Error("Failed to execute test database cleanup.", ex);
                    throw;
                }
            }
        }

        private static void DeleteTestData(MasterMindEntities context)
        {
            List<int?> playerIds = GetTestPlayerIds(context);
            List<int?> roomIds = GetTestRoomIds(context, playerIds);

            DeleteMatchHistory(context, roomIds, playerIds);
            DeletePlayerData(context, playerIds);
            DeleteRooms(context, roomIds);
            DeletePlayers(context, playerIds);
            VerifyRemoved(context, roomIds);
        }

        private static List<int?> GetTestPlayerIds(MasterMindEntities context)
        {
            return context.Player
                .Where(player => player.username.StartsWith(TestPrefix))
                .Select(player => (int?)player.player_id)
                .ToList();
        }

        private static List<int?> GetTestRoomIds(MasterMindEntities context, List<int?> playerIds)
        {
            return context.MatchRoom
                .Where(room => room.match_room_name.StartsWith(TestPrefix)
                    || playerIds.Contains(room.player_one_id)
                    || playerIds.Contains(room.player_two_id))
                .Select(room => (int?)room.match_room_id)
                .ToList();
        }

        private static void DeleteMatchHistory(MasterMindEntities context, List<int?> roomIds, List<int?> playerIds)
        {
            List<int> playerInMatchIds = context.PlayerInMatch
                .Where(playerInMatch => playerIds.Contains(playerInMatch.player_id))
                .Select(playerInMatch => playerInMatch.player_in_match_id)
                .ToList();

            context.MatchResults.RemoveRange(context.MatchResults.Where(result =>
                roomIds.Contains(result.match_room_id)
                || playerInMatchIds.Contains(result.player_one_results_id)
                || playerInMatchIds.Contains(result.player_two_results_id)));
            context.RoundsTimeResults.RemoveRange(context.RoundsTimeResults
                .Where(round => playerInMatchIds.Contains(round.player_in_match_id)));
            context.RoundsTriesResults.RemoveRange(context.RoundsTriesResults
                .Where(round => playerInMatchIds.Contains(round.player_in_match_id)));
            context.PlayerInMatch.RemoveRange(context.PlayerInMatch
                .Where(playerInMatch => playerIds.Contains(playerInMatch.player_id)));
            context.SaveChanges();
        }

        private static void DeletePlayerData(MasterMindEntities context, List<int?> playerIds)
        {
            context.PlayerReport.RemoveRange(context.PlayerReport
                .Where(report => playerIds.Contains(report.reported_player_id)
                    || playerIds.Contains(report.reported_by_player_id)));
            context.VerificationCode.RemoveRange(context.VerificationCode
                .Where(code => playerIds.Contains(code.player_id)));
            context.Friendship.RemoveRange(context.Friendship
                .Where(friendship => playerIds.Contains(friendship.requester_id)
                    || playerIds.Contains(friendship.addressee_id)));
            context.PlayerTriesRecords.RemoveRange(context.PlayerTriesRecords
                .Where(record => playerIds.Contains(record.player_id)));
            context.PlayerTimeTrialRecords.RemoveRange(context.PlayerTimeTrialRecords
                .Where(record => playerIds.Contains(record.player_id)));
            context.SaveChanges();
        }

        private static void DeleteRooms(MasterMindEntities context, List<int?> roomIds)
        {
            context.SecretCode.RemoveRange(context.SecretCode.Where(code => roomIds.Contains(code.match_room_id)));
            context.MatchRoom.RemoveRange(context.MatchRoom.Where(room => roomIds.Contains(room.match_room_id)));
            context.SaveChanges();
        }

        private static void DeletePlayers(MasterMindEntities context, List<int?> playerIds)
        {
            context.Player.RemoveRange(context.Player.Where(player => playerIds.Contains(player.player_id)));
            context.SaveChanges();
        }

        private static void VerifyRemoved(MasterMindEntities context, List<int?> roomIds)
        {
            if (context.Player.Any(player => player.username.StartsWith(TestPrefix)))
            {
                throw new InvalidOperationException("Test players were not fully removed.");
            }

            if (context.MatchRoom.Any(room => roomIds.Contains(room.match_room_id)))
            {
                throw new InvalidOperationException("Test rooms were not fully removed.");
            }
        }

        public static string GetVerificationCode(int playerId)
        {
            using (var context = new MasterMindEntities(true))
            {
                var code = context.VerificationCode.FirstOrDefault(vc => vc.player_id == playerId);
                return code?.verification_code;
            }
        }

        public static void AgeVerificationCode(int playerId, TimeSpan age)
        {
            using (var context = new MasterMindEntities(true))
            {
                var code = context.VerificationCode.First(vc => vc.player_id == playerId);
                code.created_at = DateTime.UtcNow - age;
                context.SaveChanges();
            }
        }

        public static int? GetRoomPlayerOneId(int roomId)
        {
            using (var context = new MasterMindEntities(true))
            {
                return context.MatchRoom
                    .Where(room => room.match_room_id == roomId)
                    .Select(room => room.player_one_id)
                    .FirstOrDefault();
            }
        }

        public static int? GetRoomPlayerTwoId(int roomId)
        {
            using (var context = new MasterMindEntities(true))
            {
                return context.MatchRoom
                    .Where(room => room.match_room_id == roomId)
                    .Select(room => room.player_two_id)
                    .FirstOrDefault();
            }
        }

        public static string[] GetSecretCode(int roomId)
        {
            using (var context = new MasterMindEntities(true))
            {
                var secret = context.SecretCode.First(code => code.match_room_id == roomId);
                return new[] { secret.first_color, secret.second_color, secret.third_color, secret.fourth_color };
            }
        }

        public static int[] GetTriesRecords(int playerId)
        {
            using (var context = new MasterMindEntities(true))
            {
                return context.PlayerTriesRecords
                    .Where(record => record.player_id == playerId && record.tries_record.HasValue)
                    .OrderBy(record => record.rank)
                    .Select(record => record.tries_record.Value)
                    .ToArray();
            }
        }

        public static int[] GetTimeRecords(int playerId)
        {
            using (var context = new MasterMindEntities(true))
            {
                return context.PlayerTimeTrialRecords
                    .Where(record => record.player_id == playerId && record.time_record.HasValue)
                    .OrderBy(record => record.rank)
                    .Select(record => record.time_record.Value)
                    .ToArray();
            }
        }

        public static int CountRoomsNamed(string roomName)
        {
            using (var context = new MasterMindEntities(true))
            {
                return context.MatchRoom.Count(room => room.match_room_name == roomName);
            }
        }

        public static bool DoesRoomExist(int roomId)
        {
            using (var context = new MasterMindEntities(true))
            {
                return context.MatchRoom.Any(room => room.match_room_id == roomId);
            }
        }

        public static void SetOnlineStatus(int playerId, byte? onlineStatus)
        {
            using (var context = new MasterMindEntities(true))
            {
                context.Player.First(p => p.player_id == playerId).is_online = onlineStatus;
                context.SaveChanges();
            }
        }

        public static bool DoesPlayerExist(string username)
        {
            using (var context = new MasterMindEntities(true))
            {
                return context.Player.Any(p => p.username == username);
            }
        }

        public static int CountVerificationCodes(int playerId)
        {
            using (var context = new MasterMindEntities(true))
            {
                return context.VerificationCode.Count(vc => vc.player_id == playerId);
            }
        }

        public static bool DoesVerificationCodeExist(int playerId)
        {
            using (var context = new MasterMindEntities(true))
            {
                return context.VerificationCode.Any(vc => vc.player_id == playerId);
            }
        }

        public static bool DoesReportExist(string reportedUsername)
        {
            using (var context = new MasterMindEntities(true))
            {
                var player = context.Player.FirstOrDefault(p => p.username == reportedUsername);
                return player != null
                    && context.PlayerReport.Any(report => report.reported_player_id == player.player_id);
            }
        }

        public static void SeedReports(int reportedPlayerId, int reporterId, int count)
        {
            using (var context = new MasterMindEntities(true))
            {
                var reasonId = context.ReportReasonCatalog.First().report_reason_id;
                for (int index = 0; index < count; index++)
                {
                    context.PlayerReport.Add(new PlayerReport
                    {
                        reported_player_id = reportedPlayerId,
                        reported_by_player_id = reporterId,
                        reason_id = reasonId
                    });
                }
                context.SaveChanges();
            }
        }

        public static void SetBlockedUntil(int playerId, DateTime? blockedUntil)
        {
            using (var context = new MasterMindEntities(true))
            {
                context.Player.First(p => p.player_id == playerId).blocked_until = blockedUntil;
                context.SaveChanges();
            }
        }

        public static int CountReportsAgainst(int playerId)
        {
            using (var context = new MasterMindEntities(true))
            {
                return context.PlayerReport.Count(report => report.reported_player_id == playerId);
            }
        }

        public static Data.Player CreatePlayer(string username, string email, string password)
        {
            var repository = new PlayerRepository();
            var player = new Data.Player
            {
                username = username,
                email = email,
                password = password
            };
            repository.CreatePlayer(player);
            return GetPlayerByUsername(username);
        }

        public static Data.Player GetPlayerByUsername(string username)
        {
            using (var context = new MasterMindEntities(true))
            {
                return context.Player.FirstOrDefault(p => p.username == username);
            }
        }

        public static string GetAvatarPath(int playerId)
        {
            using (var context = new MasterMindEntities(true))
            {
                var player = context.Player.FirstOrDefault(p => p.player_id == playerId);
                return player?.avatar_path;
            }
        }
    }
}
