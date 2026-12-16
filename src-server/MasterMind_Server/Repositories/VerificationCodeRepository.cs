using log4net;
using MasterMind_Server.Data;
using MasterMind_Server.Exceptions;
using System;
using System.Data;
using System.Linq;
using System.Security.Cryptography;

namespace MasterMind_Server.Repositories
{
    internal static class VerificationCodeRepository
    {
        private readonly static ILog logger = LogManager.GetLogger(typeof(VerificationCodeRepository));
        private const int CodeLength = 5;
        private const int CodeLifetimeMinutes = 10;
        private const string Digits = "0123456789";
        private const string TestVerificationCode = "00000";
        private const string TestVerificationEnabledVariable = "ENABLE_TEST_VERIFICATION_CODE";
        private const string TestVerificationUsernameVariable = "TEST_VERIFICATION_USERNAME";

        private static string GenerateVerificationCode()
        {
            string code;
            do
            {
                var bytes = new byte[CodeLength];
                using (var rng = RandomNumberGenerator.Create())
                {
                    rng.GetBytes(bytes);
                }

                var charCode = new char[CodeLength];
                for (int i = 0; i < CodeLength; i++)
                {
                    charCode[i] = Digits[bytes[i] % Digits.Length];
                }

                code = new string(charCode);
            }
            while (string.Equals(code, TestVerificationCode, StringComparison.Ordinal));

            return code;
        }

        private static DateTime GetExpirationThreshold()
        {
            return DateTime.UtcNow.AddMinutes(-CodeLifetimeMinutes);
        }

        public static string CreateVerificationCode(int playerId)
        {
            string code = GenerateVerificationCode();
            var threshold = GetExpirationThreshold();

            using (var context = new MasterMindEntities(true))
            using (var transaction = context.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                var staleCodes = context.VerificationCode
                    .Where(vc => vc.player_id == playerId || vc.created_at < threshold);
                context.VerificationCode.RemoveRange(staleCodes);

                context.VerificationCode.Add(
                    new VerificationCode
                    {
                        verification_code = code,
                        player_id = playerId,
                        created_at = DateTime.UtcNow
                    });

                context.SaveChanges();
                transaction.Commit();
            }

            return code;
        }

        public static void DeleteVerificationCode(int playerId, string code)
        {
            using (var context = new MasterMindEntities(true))
            {
                var codes = context.VerificationCode
                    .Where(vc => vc.player_id == playerId && vc.verification_code == code)
                    .ToList();
                context.VerificationCode.RemoveRange(codes);
                context.SaveChanges();
            }
        }

        public static bool AuthVerificationCode(string username, string code)
        {
#if DEBUG
            bool isTestVerificationCode = IsTestVerificationCode(username, code);
#endif
            var player = new PlayerRepository().GetPlayerByUsername(username);
            if (player == null)
            {
                return false;
            }

#if DEBUG
            if (isTestVerificationCode)
            {
                return true;
            }
#endif

            bool expired;
            bool matched = TryConsumeCode(player.player_id, code, out expired);

            if (expired)
            {
                logger.Warn("A verification code expired before being used.");
                throw new InvalidOperationException(ErrorMessages.VerificationCodeExpired.ToString());
            }

            return matched;
        }

#if DEBUG
        private static bool IsTestVerificationCode(string username, string code)
        {
            return string.Equals(
                    Environment.GetEnvironmentVariable(TestVerificationEnabledVariable),
                    bool.TrueString,
                    StringComparison.OrdinalIgnoreCase)
                && string.Equals(
                    Environment.GetEnvironmentVariable(TestVerificationUsernameVariable),
                    username,
                    StringComparison.OrdinalIgnoreCase)
                && string.Equals(code, TestVerificationCode, StringComparison.Ordinal);
        }
#endif

        private static bool TryConsumeCode(int playerId, string code, out bool expired)
        {
            var threshold = GetExpirationThreshold();
            expired = false;

            using (var context = new MasterMindEntities(true))
            using (var transaction = context.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                var authCode = context.VerificationCode.FirstOrDefault(
                    vc => vc.verification_code == code && vc.player_id == playerId);

                if (authCode == null)
                {
                    return false;
                }

                expired = authCode.created_at < threshold;
                context.VerificationCode.Remove(authCode);
                context.SaveChanges();
                transaction.Commit();

                return !expired;
            }
        }
    }
}
