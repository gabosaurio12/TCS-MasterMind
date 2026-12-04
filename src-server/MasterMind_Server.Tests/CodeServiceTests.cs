using MasterMind_Server.Exceptions;
using MasterMind_Server.Services;
using MasterMind_Server.Tests.TestSupport;
using NUnit.Framework;
using System;
using System.ServiceModel;
using PlayerEntity = MasterMind_Server.Data.Player;

namespace MasterMind_Server.Tests
{
    [TestFixture]
    [NonParallelizable]
    public class CodeServiceTests
    {
        private const string TestVerificationCode = "00000";
        private const string TestVerificationEnabledVariable = "ENABLE_TEST_VERIFICATION_CODE";
        private const string TestVerificationUsernameVariable = "TEST_VERIFICATION_USERNAME";
        private static readonly TimeSpan ExpiredAge = TimeSpan.FromMinutes(11);
        private static readonly TimeSpan ValidAge = TimeSpan.FromMinutes(9);

        private CodeService codeService;
        private PlayerEntity player;
        private string originalTestVerificationEnabled;
        private string originalTestVerificationUsername;

        [SetUp]
        public void SetUp()
        {
            originalTestVerificationEnabled = Environment.GetEnvironmentVariable(TestVerificationEnabledVariable);
            originalTestVerificationUsername = Environment.GetEnvironmentVariable(TestVerificationUsernameVariable);
            TestDatabase.CleanupTestData();
            codeService = new CodeService();
            player = TestDataFactory.CreatePlayer();
        }

        [TearDown]
        public void TearDown()
        {
            TestDatabase.CleanupTestData();
            Environment.SetEnvironmentVariable(TestVerificationEnabledVariable, originalTestVerificationEnabled);
            Environment.SetEnvironmentVariable(TestVerificationUsernameVariable, originalTestVerificationUsername);
        }

        [Test]
        public void TestSendVerificationCodeSmtpUnreachableDoesNotThrow()
        {
            Assert.DoesNotThrow(() => codeService.SendVerificationCode(player.player_id));
        }

        [Test]
        public void TestSendVerificationCodeInvalidEmailDoesNotThrow()
        {
            PlayerEntity invalidEmailPlayer = TestDatabase.CreatePlayer(
                TestDataFactory.CreateUniqueUsername(),
                "not-an-email",
                TestDataFactory.DefaultPassword);

            Assert.DoesNotThrow(() => codeService.SendVerificationCode(invalidEmailPlayer.player_id));
        }

        [Test]
        public void TestSendVerificationCodeCreatesCode()
        {
            SendCode(player.player_id);

            Assert.That(TestDatabase.DoesVerificationCodeExist(player.player_id), Is.True);
        }

        [Test]
        public void TestSendVerificationCodeReplacesPreviousCode()
        {
            SendCode(player.player_id);
            SendCode(player.player_id);

            int result = TestDatabase.CountVerificationCodes(player.player_id);

            Assert.That(result, Is.EqualTo(1));
        }

        [Test]
        public void TestAuthVerificationCodeWithValidCodeReturnsTrue()
        {
            SendCode(player.player_id);
            string code = TestDatabase.GetVerificationCode(player.player_id);

            bool result = codeService.AuthVerificationCode(player.username, code);

            Assert.That(result, Is.True);
        }

        [Test]
        public void TestAuthVerificationCodeRemovesUsedCode()
        {
            SendCode(player.player_id);
            string code = TestDatabase.GetVerificationCode(player.player_id);
            codeService.AuthVerificationCode(player.username, code);

            Assert.That(TestDatabase.DoesVerificationCodeExist(player.player_id), Is.False);
        }

#if DEBUG
        [Test]
        public void TestAuthVerificationCodeWithTestCodeDoesNotConsumeGeneratedCode()
        {
            SendCode(player.player_id);
            ConfigureTestVerification(player.username);

            bool authenticated = codeService.AuthVerificationCode(player.username, TestVerificationCode);
            bool generatedCodeExists = TestDatabase.DoesVerificationCodeExist(player.player_id);

            Assert.That(authenticated && generatedCodeExists, Is.True);
        }
#endif

        [Test]
        public void TestAuthVerificationCodeWithTestCodeRejectsOtherUsername()
        {
            ConfigureTestVerification(TestDataFactory.CreateUniqueUsername());
            SendCode(player.player_id);

            bool authenticated = codeService.AuthVerificationCode(player.username, TestVerificationCode);

            Assert.That(authenticated, Is.False);
        }

        [Test]
        public void TestAuthVerificationCodeWithTestCodeRejectsWhenDisabled()
        {
            Environment.SetEnvironmentVariable(TestVerificationEnabledVariable, bool.FalseString);
            Environment.SetEnvironmentVariable(TestVerificationUsernameVariable, player.username);
            SendCode(player.player_id);

            bool authenticated = codeService.AuthVerificationCode(player.username, TestVerificationCode);

            Assert.That(authenticated, Is.False);
        }

        [Test]
        public void TestAuthVerificationCodeWithWrongCodeReturnsFalse()
        {
            SendCode(player.player_id);

            bool result = codeService.AuthVerificationCode(player.username, "99999");

            Assert.That(result, Is.False);
        }

        [Test]
        public void TestAuthVerificationCodeWithUnknownUserReturnsFalse()
        {
            SendCode(player.player_id);
            string code = TestDatabase.GetVerificationCode(player.player_id);

            bool result = codeService.AuthVerificationCode(TestDataFactory.CreateUniqueUsername(), code);

            Assert.That(result, Is.False);
        }

        [Test]
        public void TestAuthVerificationCodeTwiceReturnsFalse()
        {
            SendCode(player.player_id);
            string code = TestDatabase.GetVerificationCode(player.player_id);
            codeService.AuthVerificationCode(player.username, code);

            bool result = codeService.AuthVerificationCode(player.username, code);

            Assert.That(result, Is.False);
        }

        [Test]
        public void TestAuthVerificationCodeExpiredThrowsFault()
        {
            SendCode(player.player_id);
            string code = TestDatabase.GetVerificationCode(player.player_id);
            TestDatabase.AgeVerificationCode(player.player_id, ExpiredAge);

            Assert.Throws<FaultException<ErrorMessage>>(
                () => codeService.AuthVerificationCode(player.username, code));
        }

        [Test]
        public void TestAuthVerificationCodeExpiredFaultMessage()
        {
            SendCode(player.player_id);
            string code = TestDatabase.GetVerificationCode(player.player_id);
            TestDatabase.AgeVerificationCode(player.player_id, ExpiredAge);

            var exception = Assert.Throws<FaultException<ErrorMessage>>(
                () => codeService.AuthVerificationCode(player.username, code));

            Assert.That(exception.Detail.Message, Is.EqualTo(ErrorMessages.VerificationCodeExpired.ToString()));
        }

        [Test]
        public void TestAuthVerificationCodeExpiredRemovesRow()
        {
            SendCode(player.player_id);
            string code = TestDatabase.GetVerificationCode(player.player_id);
            TestDatabase.AgeVerificationCode(player.player_id, ExpiredAge);

            Assert.Throws<FaultException<ErrorMessage>>(
                () => codeService.AuthVerificationCode(player.username, code));

            Assert.That(TestDatabase.DoesVerificationCodeExist(player.player_id), Is.False);
        }

        [Test]
        public void TestAuthVerificationCodeBeforeLimitReturnsTrue()
        {
            SendCode(player.player_id);
            string code = TestDatabase.GetVerificationCode(player.player_id);
            TestDatabase.AgeVerificationCode(player.player_id, ValidAge);

            bool result = codeService.AuthVerificationCode(player.username, code);

            Assert.That(result, Is.True);
        }

        [Test]
        public void TestSendVerificationCodeResetsCreatedAt()
        {
            SendCode(player.player_id);
            TestDatabase.AgeVerificationCode(player.player_id, ExpiredAge);
            SendCode(player.player_id);
            string code = TestDatabase.GetVerificationCode(player.player_id);

            bool result = codeService.AuthVerificationCode(player.username, code);

            Assert.That(result, Is.True);
        }

        private void SendCode(int playerId)
        {
            try
            {
                codeService.SendVerificationCode(playerId);
            }
            catch (FaultException<ErrorMessage>)
            {
                // The test SMTP server is unreachable; the code is stored before the email is attempted.
            }
        }

        private static void ConfigureTestVerification(string username)
        {
            Environment.SetEnvironmentVariable(TestVerificationEnabledVariable, bool.TrueString);
            Environment.SetEnvironmentVariable(TestVerificationUsernameVariable, username);
        }
    }
}
