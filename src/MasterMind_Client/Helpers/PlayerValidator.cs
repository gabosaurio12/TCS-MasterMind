using System;
using System.Text.RegularExpressions;

namespace MasterMind_Client.Helpers
{
    public static class PlayerValidator
    {
        private const int RegexTimeoutMilliseconds = 200;

        private static readonly Regex WhitespaceRegex = new Regex(
            @"\s",
            RegexOptions.None,
            TimeSpan.FromMilliseconds(RegexTimeoutMilliseconds));

        private static readonly Regex PasswordRegex = new Regex(
            @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d).{8,}$",
            RegexOptions.None,
            TimeSpan.FromMilliseconds(RegexTimeoutMilliseconds));

        private static readonly Regex EmailRegex = new Regex(
            @"^[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}$",
            RegexOptions.None,
            TimeSpan.FromMilliseconds(100));

        public static bool UsernameHasWhitespace(string username)
        {
            return WhitespaceRegex.IsMatch(username);
        }

        public static bool IsPasswordValid(string password)
        {
            if (string.IsNullOrWhiteSpace(password))
            {
                return false;
            }

            return PasswordRegex.IsMatch(password);
        }

        public static bool IsEmailValid(string email)
        {
            bool isValid = true;
            if (string.IsNullOrWhiteSpace(email))
            {
                isValid = false;
            }
            else
            {
                if (!EmailRegex.IsMatch(email))
                {
                    isValid = false;
                }

                var substringEmail = email.Split('@');
                if (substringEmail.Length > 2)
                {
                    isValid = false;
                }
            } 

            return isValid;
        }
    }
}
