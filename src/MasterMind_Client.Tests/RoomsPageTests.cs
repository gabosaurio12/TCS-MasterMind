using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Tools;
using FlaUI.UIA3;
using NUnit.Framework;
using System;
using System.Linq;
using static MasterMind_Client.UITests.UiTestHelpers;

namespace MasterMind_Client.UITests
{
    [TestFixture]
    public class RoomsPageTests
    {
        private const string TestUsername = "TestUser";
        private const string TestPassword = "TestUser123";
        private const string FiveDigitCode = "12345";
        private const string SixDigitCode = "123456";
        private const string LetterCode = "12a456";
        private const string NonexistentCode = "000000";
        private const string ErrorModalTitle = "Error";

        private Application app = null!;
        private Application guestApp = null!;
        private UIA3Automation automation = null!;
        private UIA3Automation guestAutomation = null!;
        private Window window = null!;
        private Window guestWindow = null!;

        [OneTimeSetUp]
        public void LaunchClients()
        {
            CreateTestUserAccount();
            app = ClientTestLauncher.Launch(out automation, out window);
            guestApp = ClientTestLauncher.Launch(out guestAutomation, out guestWindow);
            LoginTestUser();
            LoginGuest();
        }

        [SetUp]
        public void ResetClients()
        {
            EnsureMainPage(app, automation, window);
            EnsureMainPage(guestApp, guestAutomation, guestWindow);
        }

        [TearDown]
        public void CleanUpState()
        {
            EnsureMainPage(app, automation, window);
            EnsureMainPage(guestApp, guestAutomation, guestWindow);
        }

        [OneTimeTearDown]
        public void CloseClients()
        {
            guestApp?.Close();
            app?.Close();
            guestAutomation?.Dispose();
            automation?.Dispose();
            DeleteTestUserAccount();
        }

        [Test]
        [Order(1)]
        public void TestJoinSelectedPublicRoomOpensRoomPage()
        {
            string roomName = BuildRoomName("join");
            CreateGuestRoom(roomName, isPrivate: false);
            OpenRoomsPage();

            WaitForRoomItem(roomName).Select();
            Invoke(window, "JoinBtn");

            Assert.That(WaitForElement(window, "RoomTitleTxt").Name, Is.EqualTo(roomName));
        }

        [Test]
        [Order(2)]
        public void TestJoinWithValidCodeOpensRoomPage()
        {
            string roomName = BuildRoomName("code");
            CreateGuestRoom(roomName, isPrivate: true);
            string code = ReadRoomCode(guestWindow);

            OpenRoomsPage();
            Window modal = OpenCodeModal();
            EnterCode(modal, code);
            WaitUntilEnabled(modal, "JoinBtn");
            Invoke(modal, "JoinBtn");

            Assert.That(WaitForElement(window, "RoomTitleTxt").Name, Is.EqualTo(roomName));
        }

        [Test]
        [Order(3)]
        public void TestLoadRoomsShowsPublicRoom()
        {
            string roomName = BuildRoomName("list");
            CreateGuestRoom(roomName, isPrivate: false);
            OpenRoomsPage();

            Assert.That(WaitForRoomItem(roomName), Is.Not.Null);
        }

        [Test]
        [Order(4)]
        public void TestLoadRoomsHidesPrivateRoom()
        {
            string roomName = BuildRoomName("hidden");
            CreateGuestRoom(roomName, isPrivate: true);
            OpenRoomsPage();

            Assert.That(FindRoomItemOrNull(roomName), Is.Null);
        }

        [Test]
        [Order(5)]
        public void TestJoinWithoutSelectedRoomStaysOnRoomsPage()
        {
            OpenRoomsPage();
            Invoke(window, "JoinBtn");

            Assert.That(WaitForElement(window, "RoomsList"), Is.Not.Null);
        }

        [Test]
        [Order(6)]
        public void TestJoinWithFiveDigitCodeKeepsButtonDisabled()
        {
            OpenRoomsPage();
            Window modal = OpenCodeModal();
            EnterCode(modal, FiveDigitCode);

            Assert.That(WaitForElement(modal, "JoinBtn").IsEnabled, Is.False);
        }

        [Test]
        [Order(7)]
        public void TestJoinWithSixDigitCodeEnablesButton()
        {
            OpenRoomsPage();
            Window modal = OpenCodeModal();
            EnterCode(modal, SixDigitCode);
            WaitUntilEnabled(modal, "JoinBtn");

            Assert.That(WaitForElement(modal, "JoinBtn").IsEnabled, Is.True);
        }

        [Test]
        [Order(8)]
        public void TestJoinWithLetterCodeKeepsButtonDisabled()
        {
            OpenRoomsPage();
            Window modal = OpenCodeModal();
            EnterCode(modal, LetterCode);

            Assert.That(WaitForElement(modal, "JoinBtn").IsEnabled, Is.False);
        }

        [Test]
        [Order(9)]
        public void TestJoinWithNonexistentCodeKeepsModalOpen()
        {
            OpenRoomsPage();
            Window modal = OpenCodeModal();
            EnterCode(modal, NonexistentCode);
            WaitUntilEnabled(modal, "JoinBtn");
            Invoke(modal, "JoinBtn");

            Assert.That(FindCodeModal(), Is.Not.Null);
        }

        [Test]
        [Order(10)]
        public void TestCreateRoomWithDuplicateNameShowsError()
        {
            string roomName = BuildRoomName("dup");
            CreateGuestRoom(roomName, isPrivate: false);
            OpenRoomsPage();
            Invoke(window, "CreateBtn");
            WaitForElement(window, "CancelBtn");
            SetText(window, "RoomNameTxt", roomName);
            Invoke(window, "CreateBtn");

            Window errorModal = WaitForErrorModal();
            Assert.That(errorModal, Is.Not.Null);
            Invoke(errorModal, "ContinueBtn");
        }

        [Test]
        [Order(11)]
        public void TestCancelCodeModalStaysOnRoomsPage()
        {
            OpenRoomsPage();
            Window modal = OpenCodeModal();
            Invoke(modal, "CancelBtn");

            Assert.That(WaitForClosedCodeModal(), Is.Null);
        }

        [Test]
        [Order(12)]
        public void TestBackButtonOpensMainPage()
        {
            OpenRoomsPage();
            Invoke(window, "BackBtn");

            Assert.That(WaitForElement(window, "PlayBtn"), Is.Not.Null);
        }

        private void LoginTestUser()
        {
            SetText(window, "UsernameTxt", TestUsername);
            SetText(window, "PasswordTxt", TestPassword);
            Invoke(window, "LoginBtn");

            Window verificationModal = WaitForTopLevelWindow(app, automation,
                candidate => Has(candidate, "CodeI0Txt"));
            EnterCode(verificationModal, ClientTestLauncher.TestVerificationCode);
            Invoke(verificationModal, "ContinueBtn");

            WaitForElement(window, "PlayBtn");
        }

        private void LoginGuest()
        {
            string guestName = BuildGuestName();
            Invoke(guestWindow, "GuestBtn");
            Window modal = WaitForTopLevelWindow(guestApp, guestAutomation,
                candidate => Has(candidate, "UsernameTxt") && Has(candidate, "PlayBtn"));
            SetText(modal, "UsernameTxt", guestName);
            Invoke(modal, "PlayBtn");

            WaitForElement(guestWindow, "PlayBtn");
        }

        private void CreateGuestRoom(string roomName, bool isPrivate)
        {
            OpenRoomsPage(guestWindow);
            Invoke(guestWindow, "CreateBtn");
            WaitForElement(guestWindow, "CancelBtn");
            SetText(guestWindow, "RoomNameTxt", roomName);
            if (isPrivate)
            {
                WaitForElement(guestWindow, "PrivateBtn").AsRadioButton().IsChecked = true;
            }
            Invoke(guestWindow, "CreateBtn");

            WaitForElement(guestWindow, "RoomCodeValueLbl");
        }

        private void OpenRoomsPage()
        {
            OpenRoomsPage(window);
        }

        private static void OpenRoomsPage(Window main)
        {
            Invoke(main, "PlayBtn");
            WaitForElement(main, "RoomsList");
        }

        private Window OpenCodeModal()
        {
            Invoke(window, "CodeBtn");
            return WaitForTopLevelWindow(app, automation, candidate => Has(candidate, "CodeI0Txt"));
        }

        private string ReadRoomCode(Window main)
        {
            string? code = Retry.WhileNull(() =>
            {
                string? current = main.FindFirstDescendant(
                    cf => cf.ByAutomationId("RoomCodeValueLbl"))?.Name;
                return string.IsNullOrWhiteSpace(current) ? null : current;
            }, timeout: UiTimeout).Result;

            return code ?? throw new InvalidOperationException("The room code was not displayed.");
        }

        private ListBoxItem? FindRoomItemOrNull(string roomName)
        {
            var roomsList = window.FindFirstDescendant(
                cf => cf.ByAutomationId("RoomsList"))?.AsListBox();
            return roomsList?.Items.FirstOrDefault(
                item => string.Equals(RoomItemName(item), roomName, StringComparison.Ordinal));
        }

        private ListBoxItem WaitForRoomItem(string roomName)
        {
            var item = Retry.WhileNull(
                () => FindRoomItemOrNull(roomName),
                timeout: UiTimeout).Result;
            return item ?? throw new InvalidOperationException($"The room '{roomName}' was not listed.");
        }

        private Window? FindCodeModal()
        {
            return app.GetAllTopLevelWindows(automation)
                .FirstOrDefault(candidate => Has(candidate, "CodeI0Txt"));
        }

        private Window? WaitForClosedCodeModal()
        {
            Retry.WhileTrue(() => FindCodeModal() != null, timeout: UiTimeout);
            return FindCodeModal();
        }

        private Window WaitForErrorModal()
        {
            return WaitForTopLevelWindow(app, automation,
                candidate => candidate.Title?.Contains(ErrorModalTitle) == true);
        }

        private static string? RoomItemName(ListBoxItem item)
        {
            return item.FindFirstDescendant(cf => cf.ByAutomationId("RoomNameTxt"))?.Name;
        }

        private static string BuildRoomName(string tag)
        {
            return $"{ClientTestLauncher.TestSignupUsernamePrefix}{tag}_{BuildRandomSuffix()}";
        }
    }
}
