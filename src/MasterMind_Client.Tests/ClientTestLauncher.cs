using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using FlaUI.UIA3;
using System.Diagnostics;

namespace MasterMind_Client.UITests
{
    internal static class ClientTestLauncher
    {
        private const string ExecutablePathVariable = "MASTERMIND_CLIENT_EXE";
        private const string UiTestArgument = "--ui-test";
        private const string DeleteTestPlayerArgument = "--ui-test-delete-player";
        private const string ServerHostKey = "SERVER_HOST";
        private const string UnreachableHost = "invalid.invalid";
        private const int CleanupTimeoutMilliseconds = 30000;
        private const int SuccessfulProcessExitCode = 0;
        public const string TestSignupUsernamePrefix = "uitest_";
        public const string TestVerificationCode = "00000";
        public const string TestLoginUsername = "TestUser";
        public const string TestLoginPassword = "TestUser123";

        public static Application Launch(out UIA3Automation automation, out Window window)
        {
            return Launch(out automation, out window, UiTestArgument);
        }

        public static Application LaunchRemembered(out UIA3Automation automation, out Window window)
        {
            return Launch(out automation, out window, string.Empty);
        }

        public static Application LaunchWithUnreachableServer(string workingDirectory,
            out UIA3Automation automation, out Window window)
        {
            return Launch(out automation, out window, UiTestArgument, workingDirectory);
        }

        public static string CreateUnreachableServerDirectory()
        {
            string directory = Path.Combine(Path.GetTempPath(), "MasterMind_UiTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            File.WriteAllText(Path.Combine(directory, ".env"), $"{ServerHostKey}={UnreachableHost}{Environment.NewLine}");

            return directory;
        }

        private static Application Launch(out UIA3Automation automation, out Window window, string arguments,
            string? workingDirectory = null)
        {
            string executablePath = GetExecutablePath();
            var startInfo = new ProcessStartInfo
            {
                FileName = executablePath,
                WorkingDirectory = workingDirectory ?? Path.GetDirectoryName(executablePath)!,
                Arguments = arguments
            };

            var app = Application.Launch(startInfo);
            automation = new UIA3Automation();
            try
            {
                window = GetMainWindow(app, automation, executablePath);
            }
            catch
            {
                automation.Dispose();
                throw;
            }

            return app;
        }

        public static string GetExecutablePath()
        {
            string configuredPath = Environment.GetEnvironmentVariable(ExecutablePathVariable);
            string executablePath = string.IsNullOrWhiteSpace(configuredPath)
                ? Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,
                    "../../../../MasterMind_Client/bin/Debug/MasterMind_Client.exe"))
                : Path.GetFullPath(configuredPath);

            if (!File.Exists(executablePath))
            {
                throw new FileNotFoundException(
                    $"Client executable not found at '{executablePath}'. Set {ExecutablePathVariable} to its path.",
                    executablePath);
            }

            return executablePath;
        }

        public static void DeleteTestPlayer(string username)
        {
            if (string.IsNullOrWhiteSpace(username) || !IsDeletableTestAccount(username))
            {
                throw new ArgumentException(
                    "Only UI test accounts can be deleted by the test launcher.",
                    nameof(username));
            }

            using (Process process = StartCleanupProcess(username))
            {
                WaitForCleanup(process, username);
            }
        }

        private static bool IsDeletableTestAccount(string username)
        {
            return username.StartsWith(TestSignupUsernamePrefix, StringComparison.Ordinal)
                || string.Equals(username, TestLoginUsername, StringComparison.Ordinal);
        }

        private static Process StartCleanupProcess(string username)
        {
            string executablePath = GetExecutablePath();
            var startInfo = new ProcessStartInfo
            {
                FileName = executablePath,
                WorkingDirectory = Path.GetDirectoryName(executablePath)!,
                Arguments = $"{DeleteTestPlayerArgument} {username}"
            };

            return Process.Start(startInfo)
                ?? throw new InvalidOperationException("Could not start the client cleanup process.");
        }

        private static void WaitForCleanup(Process process, string username)
        {
            if (!process.WaitForExit(CleanupTimeoutMilliseconds))
            {
                process.Kill();
                process.WaitForExit();
                throw new TimeoutException("Timed out while deleting the UI test account.");
            }

            if (process.ExitCode != SuccessfulProcessExitCode)
            {
                throw new InvalidOperationException(
                    $"Client cleanup failed with exit code {process.ExitCode} for '{username}'.");
            }
        }

        private static Window GetMainWindow(Application app, UIA3Automation automation, string executablePath)
        {
            try
            {
                return app.GetMainWindow(automation, TimeSpan.FromSeconds(30))
                    ?? throw new InvalidOperationException("FlaUI returned no main window.");
            }
            catch (Exception exception)
            {
                string processStatus = app.HasExited
                    ? $"exited with code {app.ExitCode}"
                    : "is still running";
                throw new InvalidOperationException(
                    $"Could not attach to the client window at '{executablePath}'; the process {processStatus}.",
                    exception);
            }
        }
    }
}
