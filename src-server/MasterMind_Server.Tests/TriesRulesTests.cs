using MasterMind_Server.Services.MatchHelpers;
using NUnit.Framework;

namespace MasterMind_Server.Tests
{
    [TestFixture]
    public class TriesRulesTests
    {
        private const int NormalMaxTries = 8;

        [Test]
        public void TestGetMaxTriesEasyReturnsTen()
        {
            Assert.That(TriesRules.GetMaxTries("Easy"), Is.EqualTo(10));
        }

        [Test]
        public void TestGetMaxTriesNormalReturnsEight()
        {
            Assert.That(TriesRules.GetMaxTries("Normal"), Is.EqualTo(NormalMaxTries));
        }

        [Test]
        public void TestGetMaxTriesHardReturnsFive()
        {
            Assert.That(TriesRules.GetMaxTries("Hard"), Is.EqualTo(5));
        }

        [Test]
        public void TestGetMaxTriesEnigmaReturnsThree()
        {
            Assert.That(TriesRules.GetMaxTries("Enigma"), Is.EqualTo(3));
        }

        [Test]
        public void TestGetMaxTriesNullReturnsNormal()
        {
            Assert.That(TriesRules.GetMaxTries(null), Is.EqualTo(NormalMaxTries));
        }

        [Test]
        public void TestGetMaxTriesEmptyReturnsNormal()
        {
            Assert.That(TriesRules.GetMaxTries(string.Empty), Is.EqualTo(NormalMaxTries));
        }

        [Test]
        public void TestGetMaxTriesUnknownDifficultyReturnsNormal()
        {
            Assert.That(TriesRules.GetMaxTries("Impossible"), Is.EqualTo(NormalMaxTries));
        }

        [Test]
        public void TestGetMaxTriesLowercaseNameReturnsNormal()
        {
            Assert.That(TriesRules.GetMaxTries("easy"), Is.EqualTo(NormalMaxTries));
        }
    }
}
