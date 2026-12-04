using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Input;
using FlaUI.Core.Tools;
using FlaUI.UIA3;
using static MasterMind_Client.UITests.UiTestHelpers;

namespace MasterMind_Client.UITests
{
    [TestFixture]
    public class LoginPageTests
    {
        private const string TestUsername = "TestUser";
        private const string TestPassword = "TestUser123";
        private const string WrongPassword = "WrongPass123";
        private const string UnknownUsername = "uitest_nobody_does_not_exist";
        private const string InjectionUsername = "' OR '1'='1";
        private const string WrongCode = "99999";
        private const string ErrorModalTitle = "Error";
        private const int MaxFieldLength = 255;
        private const int OverflowFieldLength = 256;
        private static readonly TimeSpan ServerDownTimeout = TimeSpan.FromSeconds(40);
        private static readonly TimeSpan ExitTimeout = TimeSpan.FromSeconds(10);

        private Application app = null!;
        private UIA3Automation automation = null!;
        private Window window = null!;
        private string? temporaryDirectory;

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
        public void LaunchClient()
        {
            app = ClientTestLauncher.Launch(out automation, out window);
            WaitForElement(window, "LoginBtn");
        }

        [TearDown]
        public void CloseClient()
        {
            CloseApplication(app, automation);
            app.Dispose();
            if (temporaryDirectory != null && Directory.Exists(temporaryDirectory))
            {
                Directory.Delete(temporaryDirectory, recursive: true);
            }

            temporaryDirectory = null;
        }

        [Test]
        public void TestLoginValidCredentialsOpensVerificationModal()
        {
            Login(window, TestUsername, TestPassword);

            Assert.That(WaitForCodeModal(app, automation), Is.Not.Null);
        }

        [Test]
        public void TestLoginVerificationCodeOpensMainPage()
        {
            LoginAndVerify(app, automation, window);

            Assert.That(Has(window, "PlayBtn"), Is.True);
        }

        [Test]
        public void TestGuestValidNameOpensMainPage()
        {
            EnterAsGuest(app, automation, window, BuildGuestName());

            Assert.That(Has(window, "PlayBtn"), Is.True);
        }

        [Test]
        public void TestSignupLinkOpensSignupPage()
        {
            Invoke(window, "SignupLink");

            Assert.That(WaitForElement(window, "RegisterBtn"), Is.Not.Null);
        }

        [Test]
        public void TestLoginSingleCharUsernameShowsWrongCredentials()
        {
            Login(window, "a", TestPassword);

            Assert.That(ReadErrorMessage(app, automation), Does.Contain("incorrect"));
        }

        [Test]
        public void TestLoginMaxLengthPasswordShowsWrongCredentials()
        {
            Login(window, TestUsername, new string('a', MaxFieldLength));

            Assert.That(ReadErrorMessage(app, automation), Does.Contain("incorrect"));
        }

        [Test]
        public void TestUsernameMaxLengthAcceptsAllChars()
        {
            SetText(window, "UsernameTxt", new string('a', MaxFieldLength));

            Assert.That(ReadUsername(window).Length, Is.EqualTo(MaxFieldLength));
        }

        [Test]
        public void TestUsernameOverflowTypedIsTruncated()
        {
            WaitForElement(window, "UsernameTxt").Click();
            Keyboard.Type(new string('a', OverflowFieldLength));
            Retry.WhileTrue(() => ReadUsername(window).Length < MaxFieldLength, timeout: UiTimeout);

            Assert.That(ReadUsername(window).Length, Is.EqualTo(MaxFieldLength));
        }

        [Test]
        public void TestLoginEmptyUsernameShowsInvalidFieldsError()
        {
            Login(window, string.Empty, TestPassword);

            Assert.That(ReadErrorMessage(app, automation), Does.Contain("format"));
        }

        [Test]
        public void TestLoginEmptyPasswordShowsInvalidFieldsError()
        {
            Login(window, TestUsername, string.Empty);

            Assert.That(ReadErrorMessage(app, automation), Does.Contain("format"));
        }

        [Test]
        public void TestLoginBothEmptyShowsInvalidFieldsError()
        {
            Login(window, string.Empty, string.Empty);

            Assert.That(ReadErrorMessage(app, automation), Does.Contain("format"));
        }

        [Test]
        public void TestLoginWhitespaceOnlyShowsInvalidFieldsError()
        {
            Login(window, "   ", "   ");

            Assert.That(ReadErrorMessage(app, automation), Does.Contain("format"));
        }

        [Test]
        public void TestLoginUnknownUsernameShowsWrongCredentials()
        {
            Login(window, UnknownUsername, TestPassword);

            Assert.That(ReadErrorMessage(app, automation), Does.Contain("incorrect"));
        }

        [Test]
        public void TestLoginWrongPasswordShowsWrongCredentials()
        {
            Login(window, TestUsername, WrongPassword);

            Assert.That(ReadErrorMessage(app, automation), Does.Contain("incorrect"));
        }

        [Test]
        public void TestLoginInjectionUsernameShowsWrongCredentials()
        {
            Login(window, InjectionUsername, TestPassword);

            Assert.That(ReadErrorMessage(app, automation), Does.Contain("incorrect"));
        }

        [Test]
        public void TestLoginAlreadyOnlineAccountShowsAlreadyLoggedIn()
        {
            LoginAndVerify(app, automation, window);
            Application secondApp = ClientTestLauncher.Launch(out UIA3Automation secondAutomation,
                out Window secondWindow);
            try
            {
                Login(secondWindow, TestUsername, TestPassword);

                Assert.That(ReadErrorMessage(secondApp, secondAutomation),
                    Does.Contain("jugando").Or.Contain("playing"));
            }
            finally
            {
                CloseApplication(secondApp, secondAutomation);
            }
        }

        [Test]
        public void TestGuestNameOfExistingUserShowsError()
        {
            Invoke(window, "GuestBtn");
            Window modal = WaitForGuestModal(app, automation);
            SetText(modal, "UsernameTxt", TestUsername);
            Invoke(modal, "PlayBtn");

            Assert.That(WaitForErrorModal(app, automation), Is.Not.Null);
        }

        [Test]
        public void TestGuestNameOfExistingUserStaysOnLoginPage()
        {
            Invoke(window, "GuestBtn");
            Window modal = WaitForGuestModal(app, automation);
            SetText(modal, "UsernameTxt", TestUsername);
            Invoke(modal, "PlayBtn");
            WaitForErrorModal(app, automation);

            Assert.That(Has(window, "PlayBtn"), Is.False);
        }

        [Test]
        public void TestLoginFailedDoesNotOpenVerificationModal()
        {
            Login(window, TestUsername, WrongPassword);
            WaitForErrorModal(app, automation);

            Assert.That(FindCodeModal(app, automation), Is.Null);
        }

        [Test]
        public void TestLoginRememberCheckedRelaunchOpensMainPage()
        {
            SetRemember(window, true);
            LoginAndVerify(app, automation, window);
            CloseApplication(app, automation);

            app = ClientTestLauncher.LaunchRemembered(out automation, out window);

            Assert.That(WaitForElement(window, "PlayBtn"), Is.Not.Null);
            ForgetRememberedLogin();
        }

        [Test]
        public void TestLoginRememberUncheckedRelaunchStaysOnLoginPage()
        {
            SetRemember(window, false);
            LoginAndVerify(app, automation, window);
            CloseApplication(app, automation);

            app = ClientTestLauncher.LaunchRemembered(out automation, out window);

            Assert.That(WaitForElement(window, "LoginBtn"), Is.Not.Null);
        }

        [Test]
        public void TestLanguageButtonChangesPageTitle()
        {
            string originalTitle = WaitForElement(window, "PageTitleLbl").Name;

            Invoke(window, "LanguageBtn");
            Retry.WhileTrue(() => WaitForElement(window, "PageTitleLbl").Name == originalTitle,
                timeout: UiTimeout);

            Assert.That(WaitForElement(window, "PageTitleLbl").Name, Is.Not.EqualTo(originalTitle));
            Invoke(window, "LanguageBtn");
        }

        [Test]
        public void TestLoginServerUnreachableShowsDisconnectedError()
        {
            CloseApplication(app, automation);
            temporaryDirectory = ClientTestLauncher.CreateUnreachableServerDirectory();
            app = ClientTestLauncher.LaunchWithUnreachableServer(temporaryDirectory, out automation, out window);

            Login(window, TestUsername, TestPassword);

            Assert.That(ReadErrorMessage(app, automation, ServerDownTimeout),
                Does.Contain("conectado").Or.Contain("disconnected"));
        }

        [Test]
        public void TestVerificationWrongCodeKeepsModalOpen()
        {
            Login(window, TestUsername, TestPassword);
            Window codeModal = WaitForCodeModal(app, automation);
            EnterCode(codeModal, WrongCode);
            Invoke(codeModal, "ContinueBtn");
            WaitForErrorModal(app, automation);

            Assert.That(FindCodeModal(app, automation), Is.Not.Null);
        }

        [Test]
        public void TestVerificationEmptyCodeKeepsModalOpen()
        {
            Login(window, TestUsername, TestPassword);
            Window codeModal = WaitForCodeModal(app, automation);
            TryInvokeIfEnabled(codeModal, "ContinueBtn");

            Assert.That(FindCodeModal(app, automation), Is.Not.Null);
        }

        [Test]
        public void TestVerificationCancelReturnsToLoginPage()
        {
            Login(window, TestUsername, TestPassword);
            Invoke(WaitForCodeModal(app, automation), "CancelBtn");

            Assert.That(WaitForElement(window, "LoginBtn").IsEnabled, Is.True);
        }

        [Test]
        public void TestLoginFailedKeepsLoginPageActive()
        {
            Login(window, TestUsername, WrongPassword);
            WaitForErrorModal(app, automation);

            Assert.That(Has(window, "LoginBtn"), Is.True);
        }

        private static void Login(Window page, string username, string password)
        {
            SetText(page, "UsernameTxt", username);
            SetText(page, "PasswordTxt", password);
            Invoke(page, "LoginBtn");
        }

        private static void SetRemember(Window page, bool remember)
        {
            WaitForElement(page, "RememberLoginCheck").AsCheckBox().IsChecked = remember;
        }

        private void ForgetRememberedLogin()
        {
            Invoke(window, "ExitBtn");
            Window logOutModal = WaitForTopLevelWindow(app, automation, candidate => Has(candidate, "LogOutBtn"));
            Invoke(logOutModal, "LogOutBtn");
            Retry.WhileFalse(() => app.HasExited, timeout: UiTimeout);
        }

        private static string ReadErrorMessage(Application application, UIA3Automation uiAutomation)
        {
            return ReadErrorMessage(application, uiAutomation, UiTimeout);
        }

        private static string ReadErrorMessage(Application application, UIA3Automation uiAutomation,
            TimeSpan timeout)
        {
            Window? modal = Retry.WhileNull(() => application.GetAllTopLevelWindows(uiAutomation)
                .FirstOrDefault(candidate => Has(candidate, "NotificationMessageTxt")
                    && candidate.Title?.Contains(ErrorModalTitle) == true), timeout: timeout).Result;

            return modal == null
                ? throw new InvalidOperationException("The error modal was not shown.")
                : WaitForElement(modal, "NotificationMessageTxt").Name;
        }

        private static string ReadUsername(Window page)
        {
            return WaitForElement(page, "UsernameTxt").AsTextBox().Text;
        }

        private static void TryInvokeIfEnabled(Window modal, string automationId)
        {
            AutomationElement button = WaitForElement(modal, automationId);
            if (button.IsEnabled)
            {
                button.AsButton().Invoke();
            }
        }
    }
}
