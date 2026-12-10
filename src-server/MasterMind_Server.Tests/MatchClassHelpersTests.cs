using MasterMind_Server.Repositories.ClassHelpers;
using MasterMind_Server.Repositories.Enums;
using NUnit.Framework;

namespace MasterMind_Server.Tests
{
    [TestFixture]
    public class MatchClassHelpersTests
    {
        private const string PlayerOne = "alpha";
        private const string PlayerTwo = "bravo";

        [Test]
        public void TestAreBothReadyBothReadyReturnsTrue()
        {
            var participation = BuildParticipation(PlayerPossibleStatus.Ready, PlayerPossibleStatus.Ready);

            Assert.That(participation.AreBothReady, Is.True);
        }

        [Test]
        public void TestAreBothReadyOnlyPlayerOneReadyReturnsFalse()
        {
            var participation = BuildParticipation(PlayerPossibleStatus.Ready, PlayerPossibleStatus.NotReady);

            Assert.That(participation.AreBothReady, Is.False);
        }

        [Test]
        public void TestAreBothReadyOnlyPlayerTwoReadyReturnsFalse()
        {
            var participation = BuildParticipation(PlayerPossibleStatus.NotReady, PlayerPossibleStatus.Ready);

            Assert.That(participation.AreBothReady, Is.False);
        }

        [Test]
        public void TestAreBothReadyNoneReadyReturnsFalse()
        {
            var participation = BuildParticipation(PlayerPossibleStatus.NotReady, PlayerPossibleStatus.NotReady);

            Assert.That(participation.AreBothReady, Is.False);
        }

        [Test]
        public void TestAreBothReadyEscapedAndReadyReturnsFalse()
        {
            var participation = BuildParticipation(PlayerPossibleStatus.Escaped, PlayerPossibleStatus.Ready);

            Assert.That(participation.AreBothReady, Is.False);
        }

        [Test]
        public void TestGetOpponentPlayerOneReturnsPlayerTwo()
        {
            var info = BuildInfo(PlayerOne, PlayerTwo);

            Assert.That(info.GetOpponent(PlayerOne), Is.EqualTo(PlayerTwo));
        }

        [Test]
        public void TestGetOpponentPlayerTwoReturnsPlayerOne()
        {
            var info = BuildInfo(PlayerOne, PlayerTwo);

            Assert.That(info.GetOpponent(PlayerTwo), Is.EqualTo(PlayerOne));
        }

        [Test]
        public void TestGetOpponentDifferentCaseReturnsPlayerTwo()
        {
            var info = BuildInfo(PlayerOne, PlayerTwo);

            Assert.That(info.GetOpponent(PlayerOne.ToUpperInvariant()), Is.EqualTo(PlayerTwo));
        }

        [Test]
        public void TestGetOpponentNullReturnsPlayerOne()
        {
            var info = BuildInfo(PlayerOne, PlayerTwo);

            Assert.That(info.GetOpponent(null), Is.EqualTo(PlayerOne));
        }

        [Test]
        public void TestGetOpponentEmptyReturnsPlayerOne()
        {
            var info = BuildInfo(PlayerOne, PlayerTwo);

            Assert.That(info.GetOpponent(string.Empty), Is.EqualTo(PlayerOne));
        }

        [Test]
        public void TestGetOpponentUnknownUsernameReturnsPlayerOne()
        {
            var info = BuildInfo(PlayerOne, PlayerTwo);

            Assert.That(info.GetOpponent("servertest_unknown_user"), Is.EqualTo(PlayerOne));
        }

        [Test]
        public void TestGetOpponentMissingPlayerTwoReturnsNull()
        {
            var info = BuildInfo(PlayerOne, null);

            Assert.That(info.GetOpponent(PlayerOne), Is.Null);
        }

        [Test]
        public void TestGetOpponentSameNamesReturnsThatName()
        {
            var info = BuildInfo(PlayerOne, PlayerOne);

            Assert.That(info.GetOpponent(PlayerOne), Is.EqualTo(PlayerOne));
        }

        private static MatchParticipation BuildParticipation(PlayerPossibleStatus first, PlayerPossibleStatus second)
        {
            return new MatchParticipation { PlayerOneStatus = (byte)first, PlayerTwoStatus = (byte)second };
        }

        private static MatchRoomInfo BuildInfo(string playerOne, string playerTwo)
        {
            return new MatchRoomInfo { PlayerOneUsername = playerOne, PlayerTwoUsername = playerTwo };
        }
    }
}
