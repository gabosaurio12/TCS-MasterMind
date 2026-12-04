using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Tools;
using FlaUI.UIA3;
using static MasterMind_Client.UITests.UiTestHelpers;

namespace MasterMind_Client.UITests
{
    [TestFixture]
    public class CreateRoomPageTests
    {
        private const string TestUsername = "TestUser";
        private const string TestPassword = "TestUser123";
        private const int VerificationCodeLength = 5;

        private Application app;
        private UIA3Automation automation;
        private Window window;

        [OneTimeSetUp]
        public void LaunchApp()
        {
            CreateTestUserAccount();
            app = ClientTestLauncher.Launch(out automation, out window);

            Login();
            NavigateToCreateRoom();
        }

        [TearDown]
        public void CloseAnyLeftoverModal()
        {
            var leftoverModal = window.ModalWindows.FirstOrDefault();
            while (leftoverModal != null)
            {
                leftoverModal?.Close();
                leftoverModal = window.ModalWindows.FirstOrDefault();
            }
        }

        [OneTimeTearDown]
        public void CloseApp()
        {
            app.Close();
            automation.Dispose();
            DeleteTestUserAccount();
        }

        private void Login()
        {
            var usernameBox = window.FindFirstDescendant(cf => cf.ByAutomationId("UsernameTxt")).AsTextBox();
            usernameBox.Text = TestUsername;
            var passwordBox = window.FindFirstDescendant(cf => cf.ByAutomationId("PasswordTxt")).AsTextBox();
            passwordBox.Text = TestPassword;

            var loginBtn = window.FindFirstDescendant(cf => cf.ByAutomationId("LoginBtn")).AsButton();
            loginBtn.Invoke();

            var verificationModal = FindVerificationModal();
            Assert.That(verificationModal, Is.Not.Null, "The VerificationCodeModal didn't appear.");

            string code = ClientTestLauncher.TestVerificationCode;

            for (int i = 0; i < VerificationCodeLength; i++)
            {
                var codeBox = verificationModal.FindFirstDescendant(cf => cf.ByAutomationId($"CodeI{i}Txt")).AsTextBox();
                codeBox.Text = code[i].ToString();
            }

            var continueBtn = verificationModal.FindFirstDescendant(cf => cf.ByAutomationId("ContinueBtn")).AsButton();
            continueBtn.Invoke();

            var playBtn = Retry.WhileNull(() =>
                window.FindFirstDescendant(cf => cf.ByAutomationId("PlayBtn")),
                timeout: TimeSpan.FromSeconds(5)).Result!;
            Assert.That(playBtn, Is.Not.Null, "Login didn't reach MainPage.");
        }

        private Window FindVerificationModal()
        {
            return Retry.WhileNull(() =>
            {
                var allWindows = app.GetAllTopLevelWindows(automation);
                return allWindows.FirstOrDefault(w =>
                    w.FindFirstDescendant(cf => cf.ByAutomationId("CodeI0Txt")) != null);
            }, timeout: TimeSpan.FromSeconds(5)).Result!;
        }

        private void NavigateToCreateRoom()
        {
            var playBtn = window.FindFirstDescendant(cf => cf.ByAutomationId("PlayBtn")).AsButton();
            playBtn.Invoke();

            var createBtn = Retry.WhileNull(() =>
                window.FindFirstDescendant(cf => cf.ByAutomationId("CreateBtn")).AsButton(),
                timeout: TimeSpan.FromSeconds(5)).Result!;
            createBtn.Invoke();
        }

        private void SetRoomName(string roomName)
        {
            var roomNameBox = window.FindFirstDescendant(cf => cf.ByAutomationId("RoomNameTxt")).AsTextBox();
            roomNameBox.Text = roomName;
        }

        private void ClickCreate()
        {
            var createBtn = window.FindFirstDescendant(cf => cf.ByAutomationId("CreateBtn")).AsButton();
            createBtn.Invoke();
        }

        private Window WaitForErrorModal()
        {
            return Retry.WhileNull(() =>
            {
                var allWindows = app.GetAllTopLevelWindows(automation);
                return allWindows.FirstOrDefault(w => w.Title.Contains("Error"));
            }, timeout: TimeSpan.FromSeconds(5)).Result!;
        }

        [Test]
        public void TestCreateRoomNameWithSpacesShowsErrorModal()
        {
            SetRoomName("Test Room");
            ClickCreate();

            Window errorModal = WaitForErrorModal();
            Assert.That(errorModal, Is.Not.Null, "Creating a room with spaces in the name didn't show an error modal.");

            errorModal.Close();
        }

        [Test]
        public void TestCreateRoomNameEmptyShowsErrorModal()
        {
            SetRoomName("");
            ClickCreate();

            Window errorModal = WaitForErrorModal();
            Assert.That(errorModal, Is.Not.Null, "Creating a room with an empty name didn't show an error modal.");

            errorModal.Close();
        }
    }
}
