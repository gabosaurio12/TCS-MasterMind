using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Input;
using FlaUI.Core.Tools;
using FlaUI.Core.WindowsAPI;
using FlaUI.UIA3;

namespace MasterMind_Client.UITests
{
    internal static class UiTestHelpers
    {
        private const int GuidSuffixLength = 8;
        private const int ModalCloseAttempts = 5;
        private const string ErrorModalTitle = "Error";
        public static readonly TimeSpan MatchEntryTimeout = TimeSpan.FromSeconds(20);
        private static readonly TimeSpan ExitTimeout = TimeSpan.FromSeconds(10);
        private const string TestUserEmail = "uitest_testuser@example.invalid";
        private const string SuccessModalTitleEnglish = "Success";
        private const string SuccessModalTitleSpanish = "xito";
        public static readonly TimeSpan UiTimeout = TimeSpan.FromSeconds(10);

        public static void EnterCode(Window modal, string code)
        {
            for (int index = 0; index < code.Length; index++)
            {
                SetText(modal, $"CodeI{index}Txt", code[index].ToString());
            }
        }

        public static void WaitUntilEnabled(Window modal, string automationId)
        {
            Retry.WhileTrue(
                () => !WaitForElement(modal, automationId).IsEnabled,
                timeout: UiTimeout);
        }

        public static void EnsureMainPage(Application application, UIA3Automation uiAutomation, Window main)
        {
            CloseLeftoverModals(application, uiAutomation);
            if (Has(main, "EscapeBtn"))
            {
                Invoke(main, "EscapeBtn");
                WaitForElement(main, "RoomsList");
            }
            if (Has(main, "CancelBtn") && Has(main, "CreateBtn"))
            {
                Invoke(main, "CancelBtn");
                WaitForElement(main, "RoomsList");
            }
            if (Has(main, "BackBtn") && Has(main, "RoomsList"))
            {
                Invoke(main, "BackBtn");
            }

            WaitForElement(main, "PlayBtn");
        }

        public static void CloseLeftoverModals(Application application, UIA3Automation uiAutomation)
        {
            for (int attempt = 0; attempt < ModalCloseAttempts; attempt++)
            {
                Window? modal = application.GetAllTopLevelWindows(uiAutomation)
                    .FirstOrDefault(IsDismissableWindow);
                if (modal == null)
                {
                    return;
                }
                DismissWindow(modal);
            }
        }

        public static bool IsDismissableWindow(Window candidate)
        {
            return Has(candidate, "CodeI0Txt")
                || Has(candidate, "ContinueBtn")
                || (Has(candidate, "UsernameTxt") && Has(candidate, "PlayBtn"));
        }

        public static void DismissWindow(Window modal)
        {
            if (TryInvoke(modal, "ContinueBtn") || TryInvoke(modal, "CancelBtn"))
            {
                return;
            }
            modal.Close();
        }

        public static bool TryInvoke(AutomationElement container, string automationId)
        {
            var button = container.FindFirstDescendant(cf => cf.ByAutomationId(automationId));
            if (button == null)
            {
                return false;
            }
            button.AsButton().Invoke();
            return true;
        }

        public static void SetText(AutomationElement container, string automationId, string text)
        {
            WaitForElement(container, automationId).AsTextBox().Text = text;
        }

        public static void Invoke(AutomationElement container, string automationId)
        {
            WaitForElement(container, automationId).AsButton().Invoke();
        }

        public static bool Has(AutomationElement container, string automationId)
        {
            return container.FindFirstDescendant(cf => cf.ByAutomationId(automationId)) != null;
        }

        public static AutomationElement WaitForElement(AutomationElement container, string automationId)
        {
            var element = Retry.WhileNull(
                () => container.FindFirstDescendant(cf => cf.ByAutomationId(automationId)),
                timeout: UiTimeout).Result;
            return element ?? throw new InvalidOperationException($"The element '{automationId}' was not found.");
        }

        public static Window WaitForTopLevelWindow(Application application, UIA3Automation uiAutomation,
            Func<Window, bool> predicate)
        {
            var found = Retry.WhileNull(
                () => application.GetAllTopLevelWindows(uiAutomation).FirstOrDefault(predicate),
                timeout: UiTimeout).Result;
            return found ?? throw new InvalidOperationException("The expected window was not found.");
        }

        public static string BuildGuestName()
        {
            return $"{ClientTestLauncher.TestSignupUsernamePrefix}guest_{BuildRandomSuffix()}";
        }

        public static string BuildRandomSuffix()
        {
            return Guid.NewGuid().ToString("N").Substring(0, GuidSuffixLength);
        }

        public static void CreateTestUserAccount()
        {
            DeleteTestUserAccount();
            Application signupApp = ClientTestLauncher.Launch(out UIA3Automation signupAutomation, out Window signupPage);
            try
            {
                RegisterTestUser(signupApp, signupAutomation, signupPage);
            }
            finally
            {
                CloseApplication(signupApp, signupAutomation);
            }
        }

        public static void DeleteTestUserAccount()
        {
            try
            {
                ClientTestLauncher.DeleteTestPlayer(ClientTestLauncher.TestLoginUsername);
            }
            catch (Exception exception) when (exception is InvalidOperationException or TimeoutException)
            {
                TestContext.Out.WriteLine(
                    $"WARNING: could not delete the test account '{ClientTestLauncher.TestLoginUsername}': "
                    + exception.Message);
            }
        }

        private static void RegisterTestUser(Application application, UIA3Automation uiAutomation, Window page)
        {
            Invoke(page, "SignupLink");
            WaitForElement(page, "RegisterBtn");
            SetText(page, "UsernameTxt", ClientTestLauncher.TestLoginUsername);
            SetText(page, "EmailTxt", TestUserEmail);
            SetText(page, "PasswordTxt", ClientTestLauncher.TestLoginPassword);
            Invoke(page, "RegisterBtn");

            Window successModal = WaitForTopLevelWindow(application, uiAutomation,
                candidate => IsSuccessModal(candidate) && Has(candidate, "ContinueBtn"));
            Invoke(successModal, "ContinueBtn");

            Window codeModal = WaitForCodeModal(application, uiAutomation);
            EnterCode(codeModal, ClientTestLauncher.TestVerificationCode);
            Invoke(codeModal, "ContinueBtn");
            WaitForElement(page, "PlayBtn");
        }

        public static Window WaitForCodeModal(Application application, UIA3Automation uiAutomation)
        {
            Window? modal = Retry.WhileNull(
                () => FindCodeModal(application, uiAutomation),
                timeout: UiTimeout).Result;

            return modal ?? throw new InvalidOperationException(
                "The verification modal was not shown. Error modal: "
                + (TryReadErrorMessage(application, uiAutomation) ?? "none"));
        }

        public static Window? FindCodeModal(Application application, UIA3Automation uiAutomation)
        {
            return application.GetAllTopLevelWindows(uiAutomation)
                .FirstOrDefault(candidate => Has(candidate, "CodeI0Txt"));
        }

        private static bool IsSuccessModal(Window candidate)
        {
            string title = candidate.Title ?? string.Empty;
            return title.Contains(SuccessModalTitleEnglish) || title.Contains(SuccessModalTitleSpanish);
        }

        public static string? TryReadErrorMessage(Application application, UIA3Automation uiAutomation)
        {
            Window? modal = application.GetAllTopLevelWindows(uiAutomation)
                .FirstOrDefault(candidate => Has(candidate, "NotificationMessageTxt"));

            return modal?.FindFirstDescendant(cf => cf.ByAutomationId("NotificationMessageTxt"))?.Name;
        }

        public static void CloseApplication(Application application, UIA3Automation uiAutomation)
        {
            if (!application.HasExited)
            {
                CloseLeftoverWindows(application, uiAutomation);
                application.Close();
                Retry.WhileFalse(() => application.HasExited, timeout: ExitTimeout);
            }

            if (!application.HasExited)
            {
                application.Kill();
            }
        }

        private static void CloseLeftoverWindows(Application application, UIA3Automation uiAutomation)
        {
            IntPtr mainHandle = application.GetMainWindow(uiAutomation).Properties.NativeWindowHandle.Value;
            foreach (Window leftover in application.GetAllTopLevelWindows(uiAutomation))
            {
                if (leftover.Properties.NativeWindowHandle.Value != mainHandle)
                {
                    leftover.Close();
                }
            }
        }

        public static void Login(Window page, string username, string password)
        {
            SetText(page, "UsernameTxt", username);
            SetText(page, "PasswordTxt", password);
            Invoke(page, "LoginBtn");
        }

        public static string? RoomItemName(ListBoxItem item)
        {
            return item.FindFirstDescendant(cf => cf.ByAutomationId("RoomNameTxt"))?.Name;
        }

        public static void LoginAndVerify(Application application, UIA3Automation uiAutomation, Window page)
        {
            Login(page, ClientTestLauncher.TestLoginUsername, ClientTestLauncher.TestLoginPassword);
            Window codeModal = WaitForCodeModal(application, uiAutomation);
            EnterCode(codeModal, ClientTestLauncher.TestVerificationCode);
            Invoke(codeModal, "ContinueBtn");
            WaitForElement(page, "PlayBtn");
        }

        public static void EnterAsGuest(Application application, UIA3Automation uiAutomation, Window page,
            string guestName)
        {
            Invoke(page, "GuestBtn");
            Window modal = WaitForGuestModal(application, uiAutomation);
            SetText(modal, "UsernameTxt", guestName);
            Invoke(modal, "PlayBtn");
            WaitForElement(page, "PlayBtn");
        }

        public static Window WaitForGuestModal(Application application, UIA3Automation uiAutomation)
        {
            return WaitForTopLevelWindow(application, uiAutomation,
                candidate => Has(candidate, "UsernameTxt") && Has(candidate, "PlayBtn"));
        }

        public static Window WaitForErrorModal(Application application, UIA3Automation uiAutomation)
        {
            return WaitForTopLevelWindow(application, uiAutomation,
                candidate => candidate.Title?.Contains(ErrorModalTitle) == true && Has(candidate, "ContinueBtn"));
        }
        public static void EnsureRoomsPage(Window main)
        {
            if (!Has(main, "RoomsList"))
            {
                Invoke(main, "PlayBtn");
            }

            WaitForElement(main, "RoomsList");
        }

        public static string CreateRoom(Window main, string roomName, bool isPrivate, bool isTimeTrial)
        {
            EnsureRoomsPage(main);
            Invoke(main, "CreateBtn");
            WaitForElement(main, "CancelBtn");
            SetText(main, "RoomNameTxt", roomName);
            WaitForElement(main, isTimeTrial ? "TimeTrialBtn" : "TriesBtn").AsRadioButton().IsChecked = true;
            WaitForElement(main, isPrivate ? "PrivateBtn" : "PublicBtn").AsRadioButton().IsChecked = true;
            Invoke(main, "CreateBtn");

            return ReadDisplayedRoomCode(main);
        }

        public static string ReadDisplayedRoomCode(Window main)
        {
            string? code = Retry.WhileNull(() =>
            {
                string? current = main.FindFirstDescendant(cf => cf.ByAutomationId("RoomCodeValueLbl"))?.Name;
                return string.IsNullOrWhiteSpace(current) ? null : current;
            }, timeout: UiTimeout).Result;

            return code ?? throw new InvalidOperationException("The room code was not displayed.");
        }

        public static void JoinRoomByCode(Application application, UIA3Automation uiAutomation, Window main,
            string code)
        {
            OpenCodeModalFromRooms(application, uiAutomation, main, out Window modal);
            EnterCode(modal, code);
            WaitUntilEnabled(modal, "JoinBtn");
            Invoke(modal, "JoinBtn");
            WaitForElement(main, "RoomTitleTxt");
        }

        public static void TryJoinRoomByCode(Application application, UIA3Automation uiAutomation, Window main,
            string code)
        {
            OpenCodeModalFromRooms(application, uiAutomation, main, out Window modal);
            EnterCode(modal, code);
            WaitUntilEnabled(modal, "JoinBtn");
            Invoke(modal, "JoinBtn");
        }

        private static void OpenCodeModalFromRooms(Application application, UIA3Automation uiAutomation,
            Window main, out Window modal)
        {
            EnsureRoomsPage(main);
            Invoke(main, "CodeBtn");
            modal = WaitForTopLevelWindow(application, uiAutomation, candidate => Has(candidate, "CodeI0Txt"));
        }

        public static void JoinRoomFromList(Window main, string roomName)
        {
            EnsureRoomsPage(main);
            ListBoxItem item = Retry.WhileNull(() => FindRoomItemOrNull(main, roomName), timeout: UiTimeout).Result
                ?? throw new InvalidOperationException($"The room '{roomName}' was not listed.");
            item.Select();
            Invoke(main, "JoinBtn");
            WaitForElement(main, "RoomTitleTxt");
        }

        private static ListBoxItem? FindRoomItemOrNull(Window main, string roomName)
        {
            var roomsList = main.FindFirstDescendant(cf => cf.ByAutomationId("RoomsList"))?.AsListBox();
            return roomsList?.Items.FirstOrDefault(
                item => string.Equals(RoomItemName(item), roomName, StringComparison.Ordinal));
        }

        public static void SendChatMessage(Window page, string text)
        {
            SetText(page, "MessageTxt", text);
            WaitUntilEnabled(page, "SendBtn");
            Invoke(page, "SendBtn");
        }

        public static bool WaitForChatText(Window page, string text)
        {
            return Retry.WhileFalse(() => CountChatOccurrences(page, text) > 0, timeout: UiTimeout).Result;
        }

        public static bool WaitForChatCount(Window page, string text, int expected)
        {
            return Retry.WhileFalse(() => CountChatOccurrences(page, text) == expected, timeout: UiTimeout).Result;
        }

        public static int CountChatOccurrences(Window page, string text)
        {
            string chat = page.FindFirstDescendant(cf => cf.ByAutomationId("ChatTxt"))?.Name ?? string.Empty;
            return chat.Split(new[] { text }, StringSplitOptions.None).Length - 1;
        }

        public static bool IsVisibleElement(AutomationElement page, string automationId)
        {
            AutomationElement? element = page.FindFirstDescendant(cf => cf.ByAutomationId(automationId));
            return element != null && !element.IsOffscreen;
        }

        public static bool WaitForVisibleElement(AutomationElement page, string automationId)
        {
            return Retry.WhileFalse(() => IsVisibleElement(page, automationId), timeout: UiTimeout).Result;
        }

        public static string? DetectMatchMode(Window page)
        {
            if (Has(page, "ClockTxt"))
            {
                return "TimeTrial";
            }

            return Has(page, "RemainingTriesTxt") ? "Tries" : null;
        }

        public static string WaitForMatchMode(Window page)
        {
            return Retry.WhileNull(() => DetectMatchMode(page), timeout: MatchEntryTimeout).Result ?? string.Empty;
        }

        public static void ExitMatchFromMenu(Application application, UIA3Automation uiAutomation, Window page)
        {
            page.Focus();
            Keyboard.Type(VirtualKeyShort.ESCAPE);
            Window menu = WaitForTopLevelWindow(application, uiAutomation, candidate => Has(candidate, "ExitGameBtn"));
            Invoke(menu, "ExitGameBtn");
            WaitForElement(page, "RoomsList");
        }

        public static void LeaveRoomByCodeIfMember(Application application, UIA3Automation uiAutomation,
            Window main, string roomCode)
        {
            if (string.IsNullOrEmpty(roomCode) || DetectMatchMode(main) != null)
            {
                return;
            }

            if (!Has(main, "PlayBtn") && !Has(main, "RoomsList"))
            {
                return;
            }

            TryJoinRoomByCode(application, uiAutomation, main, roomCode);
            bool joined = Retry.WhileFalse(() => Has(main, "RoomTitleTxt"), timeout: UiTimeout).Result;
            if (joined)
            {
                Invoke(main, "EscapeBtn");
                WaitForElement(main, "RoomsList");
            }

            CloseLeftoverModals(application, uiAutomation);
        }

        public static void LeaveRoomIfInside(Application application, UIA3Automation uiAutomation, Window page)
        {
            if (DetectMatchMode(page) != null)
            {
                ExitMatchFromMenu(application, uiAutomation, page);
            }

            if (Has(page, "EscapeBtn"))
            {
                Invoke(page, "EscapeBtn");
                WaitForElement(page, "RoomsList");
            }
        }

    }
}