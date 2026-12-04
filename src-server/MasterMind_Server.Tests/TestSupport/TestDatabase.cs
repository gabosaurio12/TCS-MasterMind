using log4net;
using MasterMind_Server.Data;
using MasterMind_Server.Repositories;
using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;

namespace MasterMind_Server.Tests.TestSupport
{
    internal static class TestDatabase
    {
        private static readonly ILog logger = LogManager.GetLogger(typeof(TestDatabase));

        public static void CleanupTestData()
        {
            using (var context = new MasterMindEntities(true))
            {
                string connectionString = context.Database.Connection.ConnectionString;

                using (var connection = new SqlConnection(connectionString))
                {
                    connection.Open();
                    using (var transaction = connection.BeginTransaction())
                    {
                        try
                        {
                            ExecuteCleanup(connection, transaction);
                            transaction.Commit();
                        }
                        catch (SqlException ex)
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
            }
        }

        private static void ExecuteCleanup(SqlConnection connection, SqlTransaction transaction)
        {
            string sql = @"
                DECLARE @Prefix NVARCHAR(50) = 'servertest_%';

                CREATE TABLE #TestPlayers (player_id INT PRIMARY KEY);
                CREATE TABLE #TestRooms (match_room_id INT PRIMARY KEY);

                INSERT INTO #TestPlayers
                SELECT player_id FROM dbo.Player WHERE username LIKE @Prefix;

                INSERT INTO #TestRooms
                SELECT match_room_id FROM dbo.MatchRoom
                WHERE match_room_name LIKE @Prefix
                   OR player_one_id IN (SELECT player_id FROM #TestPlayers)
                   OR player_two_id IN (SELECT player_id FROM #TestPlayers);

                DELETE FROM dbo.GameInvitation
                WHERE requester_id IN (SELECT player_id FROM #TestPlayers)
                   OR addressee_id IN (SELECT player_id FROM #TestPlayers)
                   OR match_room_id IN (SELECT match_room_id FROM #TestRooms);

                DELETE FROM dbo.MatchResults
                WHERE match_room_id IN (SELECT match_room_id FROM #TestRooms)
                   OR player_one_results_id IN (
                       SELECT player_in_match_id FROM dbo.PlayerInMatch
                       WHERE player_id IN (SELECT player_id FROM #TestPlayers))
                   OR player_two_results_id IN (
                       SELECT player_in_match_id FROM dbo.PlayerInMatch
                       WHERE player_id IN (SELECT player_id FROM #TestPlayers));

                DELETE FROM dbo.RoundsTimeResults
                WHERE player_in_match_id IN (
                    SELECT player_in_match_id FROM dbo.PlayerInMatch
                    WHERE player_id IN (SELECT player_id FROM #TestPlayers));

                DELETE FROM dbo.RoundsTriesResults
                WHERE player_in_match_id IN (
                    SELECT player_in_match_id FROM dbo.PlayerInMatch
                    WHERE player_id IN (SELECT player_id FROM #TestPlayers));

                DELETE FROM dbo.PlayerInMatch
                WHERE player_id IN (SELECT player_id FROM #TestPlayers);

                DELETE FROM dbo.TimeTrialConfig
                WHERE match_room_id IN (SELECT match_room_id FROM #TestRooms);

                DELETE FROM dbo.TriesConfig
                WHERE match_room_id IN (SELECT match_room_id FROM #TestRooms);

                DELETE FROM dbo.SecretCode
                WHERE match_room_id IN (SELECT match_room_id FROM #TestRooms);

                DELETE FROM dbo.PlayerReport
                WHERE reported_player_id IN (SELECT player_id FROM #TestPlayers)
                   OR reported_by_player_id IN (SELECT player_id FROM #TestPlayers);

                DELETE FROM dbo.VerificationCode
                WHERE player_id IN (SELECT player_id FROM #TestPlayers);

                DELETE FROM dbo.Friendship
                WHERE requester_id IN (SELECT player_id FROM #TestPlayers)
                   OR addressee_id IN (SELECT player_id FROM #TestPlayers);

                DELETE FROM dbo.PlayerTriesRecords
                WHERE player_id IN (SELECT player_id FROM #TestPlayers);

                DELETE FROM dbo.PlayerTimeTrialRecords
                WHERE player_id IN (SELECT player_id FROM #TestPlayers);

                DELETE FROM dbo.MatchRoom
                WHERE match_room_id IN (SELECT match_room_id FROM #TestRooms);

                DELETE FROM dbo.Player
                WHERE player_id IN (SELECT player_id FROM #TestPlayers);

                IF EXISTS (SELECT 1 FROM dbo.Player WHERE username LIKE @Prefix)
                    THROW 51000, 'Test players were not fully removed.', 1;

                IF EXISTS (
                    SELECT 1 FROM dbo.MatchRoom
                    WHERE match_room_id IN (SELECT match_room_id FROM #TestRooms))
                    THROW 51001, 'Test rooms were not fully removed.', 1;
            ";

            using (var command = new SqlCommand(sql, connection, transaction))
            {
                command.ExecuteNonQuery();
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
