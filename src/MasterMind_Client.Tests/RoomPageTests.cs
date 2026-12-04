using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using FlaUI.UIA3;
using NUnit.Framework;
using System;
using static MasterMind_Client.UITests.UiTestHelpers;

namespace MasterMind_Client.UITests
{
    [TestFixture]
    public class RoomPageTests
    {
        private const string TriesMode = "Tries";
        private const string TimeTrialMode = "TimeTrial";
        private const string OwnerMessage = "hola desde el dueno";
        private const string GuestMessage = "respuesta del invitado";
        private const string SingleCharacterMessage = "x";
        private const string WhitespaceMessage = "   ";
        private const string NonexistentCode = "000000";
        private const int RepeatedMessageCount = 2;
        private const int NoMatchObservationMilliseconds = 8000;
        private static readonly TimeSpan CountdownWait = TimeSpan.FromSeconds(15);

        private Application ownerApp = null!;
        private UIA3Automation ownerAutomation = null!;
        private Window ownerWindow = null!;
        private Application guestApp = null!;
        private UIA3Automation guestAutomation = null!;
        private Window guestWindow = null!;
        private string roomName = string.Empty;
        private string roomCode = string.Empty;

        [OneTimeSetUp]
        public void CreateAccount()
        {
            CreateTestUserAccount();
        }

        [OneTimeTearDown]
        public void DeleteAccount()
        {
            DeleteTestUserAccount();
        }

        [SetUp]
        public void LaunchClients()
        {
            ownerApp = ClientTestLauncher.Launch(out ownerAutomation, out ownerWindow);
            LoginAndVerify(ownerApp, ownerAutomation, ownerWindow);
            guestApp = ClientTestLauncher.Launch(out guestAutomation, out guestWindow);
            EnterAsGuest(guestApp, guestAutomation, guestWindow, BuildGuestName());
            roomName = BuildRoomName();
            roomCode = string.Empty;
        }

        [TearDown]
        public void CleanUpClients()
        {
            try
            {
                LeaveRoomIfInside(guestApp, guestAutomation, guestWindow);
                LeaveRoomByCodeIfMember(guestApp, guestAutomation, guestWindow, roomCode);
                LeaveRoomIfInside(ownerApp, ownerAutomation, ownerWindow);
                LeaveRoomByCodeIfMember(ownerApp, ownerAutomation, ownerWindow, roomCode);
            }
            finally
            {
                CloseApplication(guestApp, guestAutomation);
                guestApp.Dispose();
                CloseApplication(ownerApp, ownerAutomation);
                ownerApp.Dispose();
            }
        }

        [Test]
        public void TestJoinPrivateRoomByCodeEntersRoomPage()
        {
            ArrangeOwnerRoom(isPrivate: true, isTimeTrial: false);

            JoinRoomByCode(guestApp, guestAutomation, guestWindow, roomCode);

            Assert.That(WaitForElement(guestWindow, "RoomTitleTxt").Name, Is.EqualTo(roomName));
        }

        [Test]
        public void TestJoinPublicRoomFromListEntersRoomPage()
        {
            ArrangeOwnerRoom(isPrivate: false, isTimeTrial: false);

            JoinRoomFromList(guestWindow, roomName);

            Assert.That(WaitForElement(guestWindow, "RoomTitleTxt").Name, Is.EqualTo(roomName));
        }

        [Test]
        public void TestOwnerMessageAppearsInGuestChat()
        {
            ArrangeRoomWithGuest(isPrivate: true, isTimeTrial: false);

            SendChatMessage(ownerWindow, OwnerMessage);

            Assert.That(WaitForChatText(guestWindow, OwnerMessage), Is.True);
        }

        [Test]
        public void TestGuestMessageAppearsInOwnerChat()
        {
            ArrangeRoomWithGuest(isPrivate: true, isTimeTrial: false);

            SendChatMessage(guestWindow, GuestMessage);

            Assert.That(WaitForChatText(ownerWindow, GuestMessage), Is.True);
        }

        [Test]
        public void TestSingleCharacterMessageAppearsInChat()
        {
            ArrangeRoomWithGuest(isPrivate: false, isTimeTrial: false);

            SendChatMessage(ownerWindow, SingleCharacterMessage);

            Assert.That(WaitForChatText(guestWindow, SingleCharacterMessage), Is.True);
        }

        [Test]
        public void TestEmptyMessageDisablesSendButton()
        {
            ArrangeOwnerRoom(isPrivate: true, isTimeTrial: false);
            SetText(ownerWindow, "MessageTxt", string.Empty);

            Assert.That(WaitForElement(ownerWindow, "SendBtn").IsEnabled, Is.False);
        }

        [Test]
        public void TestWhitespaceMessageDisablesSendButton()
        {
            ArrangeOwnerRoom(isPrivate: true, isTimeTrial: false);
            SetText(ownerWindow, "MessageTxt", WhitespaceMessage);

            Assert.That(WaitForElement(ownerWindow, "SendBtn").IsEnabled, Is.False);
        }

        [Test]
        public void TestRepeatedMessageAppearsTwiceInChat()
        {
            ArrangeRoomWithGuest(isPrivate: true, isTimeTrial: false);
            SendChatMessage(ownerWindow, OwnerMessage);
            WaitForChatText(guestWindow, OwnerMessage);

            SendChatMessage(ownerWindow, OwnerMessage);

            Assert.That(WaitForChatCount(guestWindow, OwnerMessage, RepeatedMessageCount), Is.True);
        }

        [Test]
        public void TestJoinNonexistentCodeShowsErrorModal()
        {
            OpenOwnerRoomsPage();
            TryJoinRoomByCode(ownerApp, ownerAutomation, ownerWindow, NonexistentCode);

            Assert.That(WaitForErrorModal(ownerApp, ownerAutomation), Is.Not.Null);
        }

        [Test]
        public void TestOwnerReadyShowsUnreadyButton()
        {
            ArrangeOwnerRoom(isPrivate: true, isTimeTrial: false);
            Invoke(ownerWindow, "ReadyBtn");

            Assert.That(WaitForVisibleElement(ownerWindow, "UnreadyBtn"), Is.True);
        }

        [Test]
        public void TestOwnerUnreadyAfterReadyShowsReadyButton()
        {
            ArrangeOwnerRoom(isPrivate: true, isTimeTrial: false);
            Invoke(ownerWindow, "ReadyBtn");
            WaitForVisibleElement(ownerWindow, "UnreadyBtn");
            Invoke(ownerWindow, "UnreadyBtn");

            Assert.That(WaitForVisibleElement(ownerWindow, "ReadyBtn"), Is.True);
        }

        [Test]
        public void TestOwnerReadyAloneDoesNotStartCountdown()
        {
            ArrangeRoomWithGuest(isPrivate: true, isTimeTrial: false);
            Invoke(ownerWindow, "ReadyBtn");
            WaitForVisibleElement(ownerWindow, "UnreadyBtn");

            Assert.That(IsVisibleElement(ownerWindow, "CountdownLbl"), Is.False);
        }

        [Test]
        public void TestBothReadyStartsCountdown()
        {
            ArrangeRoomWithGuest(isPrivate: true, isTimeTrial: false);
            ReadyBoth();

            Assert.That(WaitForVisibleElement(ownerWindow, "CountdownLbl"), Is.True);
        }

        [TestCase(true, false)]
        [TestCase(false, false)]
        [TestCase(true, true)]
        [TestCase(false, true)]
        public void TestReadyBothEntersMatchPage(bool isPrivate, bool isTimeTrial)
        {
            ArrangeRoomWithGuest(isPrivate, isTimeTrial);
            ReadyBoth();

            Assert.That(WaitForMatchMode(ownerWindow), Is.EqualTo(ExpectedMode(isTimeTrial)));
        }

        [TestCase(true, false)]
        [TestCase(false, true)]
        public void TestExitMatchFromMenuReturnsRoomsPage(bool isPrivate, bool isTimeTrial)
        {
            ArrangeRoomWithGuest(isPrivate, isTimeTrial);
            ReadyBoth();
            WaitForMatchMode(ownerWindow);

            ExitMatchFromMenu(ownerApp, ownerAutomation, ownerWindow);

            Assert.That(Has(ownerWindow, "RoomsList"), Is.True);
        }

        [Test]
        public void TestEscapeFromRoomReturnsRoomsPage()
        {
            ArrangeOwnerRoom(isPrivate: false, isTimeTrial: false);
            Invoke(ownerWindow, "EscapeBtn");

            Assert.That(WaitForElement(ownerWindow, "RoomsList"), Is.Not.Null);
        }

        [Test]
        public void TestEscapeFromRoomShowsFreeSlotToGuest()
        {
            ArrangeRoomWithGuest(isPrivate: false, isTimeTrial: false);
            Invoke(ownerWindow, "EscapeBtn");

            Assert.That(WaitForVisibleElement(guestWindow, "InvitePlayerOneBtn"), Is.True);
        }

        [Test]
        public void TestEscapeDuringCountdownReturnsRoomsPage()
        {
            ArrangeRoomWithGuest(isPrivate: true, isTimeTrial: false);
            ReadyBoth();
            WaitForVisibleElement(ownerWindow, "CountdownLbl");
            Invoke(ownerWindow, "EscapeBtn");

            Assert.That(WaitForElement(ownerWindow, "RoomsList"), Is.Not.Null);
        }

        [Test]
        public void TestEscapeDuringCountdownDoesNotEnterMatch()
        {
            ArrangeRoomWithGuest(isPrivate: true, isTimeTrial: false);
            ReadyBoth();
            WaitForVisibleElement(ownerWindow, "CountdownLbl");
            Invoke(ownerWindow, "EscapeBtn");
            System.Threading.Thread.Sleep(NoMatchObservationMilliseconds);

            Assert.That(DetectMatchMode(ownerWindow), Is.Null);
        }

        [Test]
        public void TestGuestUnreadyDuringCountdownCancelsCountdown()
        {
            ArrangeRoomWithGuest(isPrivate: true, isTimeTrial: false);
            ReadyBoth();
            WaitForVisibleElement(ownerWindow, "CountdownLbl");
            Invoke(guestWindow, "UnreadyBtn");
            System.Threading.Thread.Sleep(NoMatchObservationMilliseconds);

            Assert.That(IsVisibleElement(ownerWindow, "CountdownLbl"), Is.False);
        }

        private void ArrangeOwnerRoom(bool isPrivate, bool isTimeTrial)
        {
            roomCode = CreateRoom(ownerWindow, roomName, isPrivate, isTimeTrial);
        }

        private void ArrangeRoomWithGuest(bool isPrivate, bool isTimeTrial)
        {
            ArrangeOwnerRoom(isPrivate, isTimeTrial);
            if (isPrivate)
            {
                JoinRoomByCode(guestApp, guestAutomation, guestWindow, roomCode);
            }
            else
            {
                JoinRoomFromList(guestWindow, roomName);
            }
        }

        private void OpenOwnerRoomsPage()
        {
            Invoke(ownerWindow, "PlayBtn");
            WaitForElement(ownerWindow, "RoomsList");
        }

        private void ReadyBoth()
        {
            Invoke(ownerWindow, "ReadyBtn");
            Invoke(guestWindow, "ReadyBtn");
        }

        private static string ExpectedMode(bool isTimeTrial)
        {
            return isTimeTrial ? TimeTrialMode : TriesMode;
        }

        private static string BuildRoomName()
        {
            return $"{ClientTestLauncher.TestSignupUsernamePrefix}room_{BuildRandomSuffix()}";
        }
    }
}
