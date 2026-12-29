using MasterMind_Server.Exceptions;
using MasterMind_Server.Repositories;
using MasterMind_Server.Services;
using MasterMind_Server.Tests.TestSupport;
using NUnit.Framework;
using System;
using System.ServiceModel;
using System.Text.RegularExpressions;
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
        private const string WrongCode = "99999";
        private const string ShortCode = "1234";
        private const string LongCode = "123456";
        private const string EmptyEmail = "";
        private static readonly Regex FiveDigitsPattern = new Regex("^[0-9]{5}$");
        private static readonly TimeSpan ExpiredAge = TimeSpan.FromMinutes(11);
        private static readonly TimeSpan JustExpiredAge = TimeSpan.FromMinutes(10).Add(TimeSpan.FromSeconds(1));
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
        public void TestSendVerificationCodeInvalidEmailThrowsSendEmailError()
        {
            PlayerEntity invalidEmailPlayer = TestDatabase.CreatePlayer(
                TestDataFactory.CreateUniqueUsername(),
                "not-an-email",
                TestDataFactory.DefaultPassword);

            Assert.That(
                () => codeService.SendVerificationCode(invalidEmailPlayer.player_id),
                Throws.TypeOf<FaultException<ErrorMessage>>()
                    .With.Property("Detail").Property("Message").EqualTo(ErrorMessages.SendEmailError.ToString()));
        }

        [Test]
        public void TestSendVerificationCodeInvalidEmailRemovesCode()
        {
            PlayerEntity invalidEmailPlayer = TestDatabase.CreatePlayer(
                TestDataFactory.CreateUniqueUsername(),
                "not-an-email",
                TestDataFactory.DefaultPassword);

            Assert.That(
                () => RunAndRequireCodeRemoval(
                    () => codeService.SendVerificationCode(invalidEmailPlayer.player_id),
                    invalidEmailPlayer.player_id),
                Throws.TypeOf<FaultException<ErrorMessage>>()
                    .With.Property("Detail").Property("Message")
                    .EqualTo(ErrorMessages.SendEmailError.ToString()));
        }

        [Test]
        public void TestSendVerificationCodeEmptyEmailStoresCode()
        {
            PlayerEntity emptyEmailPlayer = TestDatabase.CreatePlayer(
                TestDataFactory.CreateUniqueUsername(),
                EmptyEmail,
                TestDataFactory.DefaultPassword);

            SendCode(emptyEmailPlayer.player_id);

            Assert.That(TestDatabase.DoesVerificationCodeExist(emptyEmailPlayer.player_id), Is.True);
        }

        [Test]
        public void TestSendVerificationCodeCreatesCode()
        {
            SendCode(player.player_id);

            Assert.That(TestDatabase.DoesVerificationCodeExist(player.player_id), Is.True);
        }

        [Test]
        public void TestSendVerificationCodeStoresFiveDigitCode()
        {
            SendCode(player.player_id);
            string code = TestDatabase.GetVerificationCode(player.player_id);

            Assert.That(FiveDigitsPattern.IsMatch(code), Is.True);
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
        public void TestSendVerificationCodeKeepsOtherPlayersCode()
        {
            PlayerEntity otherPlayer = TestDataFactory.CreatePlayer();
            SendCode(otherPlayer.player_id);
            SendCode(player.player_id);

            Assert.That(TestDatabase.DoesVerificationCodeExist(otherPlayer.player_id), Is.True);
        }

        [Test]
        public void TestSendVerificationCodePurgesOtherExpiredCode()
        {
            PlayerEntity otherPlayer = TestDataFactory.CreatePlayer();
            SendCode(otherPlayer.player_id);
            TestDatabase.AgeVerificationCode(otherPlayer.player_id, ExpiredAge);
            SendCode(player.player_id);

            Assert.That(TestDatabase.DoesVerificationCodeExist(otherPlayer.player_id), Is.False);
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

        [Test]
        public void TestAuthVerificationCodeNullUsernameReturnsFalse()
        {
            SendCode(player.player_id);
            string code = TestDatabase.GetVerificationCode(player.player_id);

            bool result = codeService.AuthVerificationCode(null, code);

            Assert.That(result, Is.False);
        }

        [Test]
        public void TestAuthVerificationCodeNullCodeReturnsFalse()
        {
            SendCode(player.player_id);

            bool result = codeService.AuthVerificationCode(player.username, null);

            Assert.That(result, Is.False);
        }

        [Test]
        public void TestAuthVerificationCodeEmptyCodeReturnsFalse()
        {
            SendCode(player.player_id);

            bool result = codeService.AuthVerificationCode(player.username, string.Empty);

            Assert.That(result, Is.False);
        }

        [Test]
        public void TestAuthVerificationCodeShortCodeReturnsFalse()
        {
            SendCode(player.player_id);

            bool result = codeService.AuthVerificationCode(player.username, ShortCode);

            Assert.That(result, Is.False);
        }

        [Test]
        public void TestAuthVerificationCodeLongCodeReturnsFalse()
        {
            SendCode(player.player_id);

            bool result = codeService.AuthVerificationCode(player.username, LongCode);

            Assert.That(result, Is.False);
        }

        [Test]
        public void TestAuthVerificationCodeWrongCodeKeepsGeneratedCode()
        {
            SendCode(player.player_id);

            codeService.AuthVerificationCode(player.username, WrongCode);

            Assert.That(TestDatabase.DoesVerificationCodeExist(player.player_id), Is.True);
        }

        [Test]
        public void TestAuthVerificationCodeWrongCodeKeepsGeneratedCodeUsable()
        {
            SendCode(player.player_id);
            string code = TestDatabase.GetVerificationCode(player.player_id);
            codeService.AuthVerificationCode(player.username, WrongCode);

            bool result = codeService.AuthVerificationCode(player.username, code);

            Assert.That(result, Is.True);
        }

#if DEBUG
        [Test]
        public void TestAuthVerificationCodeWithTestCodeReturnsTrue()
        {
            SendCode(player.player_id);
            ConfigureTestVerification(player.username);

            bool authenticated = codeService.AuthVerificationCode(player.username, TestVerificationCode);

            Assert.That(authenticated, Is.True);
        }

        [Test]
        public void TestAuthVerificationCodeWithTestCodeKeepsGeneratedCode()
        {
            SendCode(player.player_id);
            ConfigureTestVerification(player.username);

            codeService.AuthVerificationCode(player.username, TestVerificationCode);

            Assert.That(TestDatabase.DoesVerificationCodeExist(player.player_id), Is.True);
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

            bool result = codeService.AuthVerificationCode(player.username, WrongCode);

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

            Assert.That(
                () => codeService.AuthVerificationCode(player.username, code),
                Throws.TypeOf<FaultException<ErrorMessage>>()
                    .With.Property("Detail").Property("Message")
                    .EqualTo(ErrorMessages.VerificationCodeExpired.ToString()));
        }

        [Test]
        public void TestAuthVerificationCodeExpiredRemovesRow()
        {
            SendCode(player.player_id);
            string code = TestDatabase.GetVerificationCode(player.player_id);
            TestDatabase.AgeVerificationCode(player.player_id, ExpiredAge);

            Assert.That(
                () => RunAndRequireCodeRemoval(
                    () => codeService.AuthVerificationCode(player.username, code),
                    player.player_id),
                Throws.TypeOf<FaultException<ErrorMessage>>()
                    .With.Property("Detail").Property("Message")
                    .EqualTo(ErrorMessages.VerificationCodeExpired.ToString()));
        }

        [Test]
        public void TestAuthVerificationCodeJustAfterLimitThrowsFault()
        {
            SendCode(player.player_id);
            string code = TestDatabase.GetVerificationCode(player.player_id);
            TestDatabase.AgeVerificationCode(player.player_id, JustExpiredAge);

            Assert.Throws<FaultException<ErrorMessage>>(
                () => codeService.AuthVerificationCode(player.username, code));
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

        private static void SendCode(int playerId)
        {
            VerificationCodeRepository.CreateVerificationCode(playerId);
        }

        private void RunAndRequireCodeRemoval(Action operation, int playerId)
        {
            try
            {
                operation();
                throw new InvalidOperationException("The operation was expected to fail.");
            }
            catch (FaultException<ErrorMessage> fault)
            {
                if (TestDatabase.DoesVerificationCodeExist(playerId))
                {
                    throw new InvalidOperationException("The failed operation retained its verification code.", fault);
                }

                throw;
            }
        }

        private static void ConfigureTestVerification(string username)
        {
            Environment.SetEnvironmentVariable(TestVerificationEnabledVariable, bool.TrueString);
            Environment.SetEnvironmentVariable(TestVerificationUsernameVariable, username);
        }
    }
}
