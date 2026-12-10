using MasterMind_Server.Services.MatchHelpers;
using NUnit.Framework;
using System;

namespace MasterMind_Server.Tests
{
    [TestFixture]
    public class ClueCalculatorTests
    {
        private const int CodeLength = 4;
        private static readonly string[] secretCode = { "Blue", "Green", "Red", "Yellow" };

        [Test]
        public void TestCalculateExactMatchAllBlack()
        {
            var clues = ClueCalculator.Calculate(secretCode, secretCode);

            Assert.That(clues, Is.EqualTo(new[] { "Black", "Black", "Black", "Black" }));
        }

        [Test]
        public void TestCalculateNoCoincidenceAllNone()
        {
            var guess = new[] { "White", "Orange", "White", "Orange" };

            var clues = ClueCalculator.Calculate(secretCode, guess);

            Assert.That(clues, Is.EqualTo(new[] { "None", "None", "None", "None" }));
        }

        [Test]
        public void TestCalculateShiftedColoursAllWhite()
        {
            var guess = new[] { "Green", "Blue", "Yellow", "Red" };

            var clues = ClueCalculator.Calculate(secretCode, guess);

            Assert.That(clues, Is.EqualTo(new[] { "White", "White", "White", "White" }));
        }

        [Test]
        public void TestCalculateRepeatedGuessColourMarksOnlyAvailableOnes()
        {
            var guess = new[] { "Red", "Red", "Red", "Red" };

            var clues = ClueCalculator.Calculate(secretCode, guess);

            Assert.That(clues, Is.EqualTo(new[] { "None", "None", "Black", "None" }));
        }

        [Test]
        public void TestCalculateRepeatedSecretColourMarksBlackAndWhite()
        {
            var secretWithRepeats = new[] { "Red", "Red", "Blue", "White" };
            var guess = new[] { "Blue", "Red", "Red", "Orange" };

            var clues = ClueCalculator.Calculate(secretWithRepeats, guess);

            Assert.That(clues, Is.EqualTo(new[] { "White", "Black", "White", "None" }));
        }

        [Test]
        public void TestIsExactMatchWithWhiteClueReturnsFalse()
        {
            var isExact = ClueCalculator.IsExactMatch(new[] { "Black", "Black", "Black", "White" });

            Assert.That(isExact, Is.False);
        }

        [Test]
        public void TestCalculateOneBlackRestNoneMarksSingleBlack()
        {
            var guess = new[] { "Blue", "White", "Orange", "White" };

            var clues = ClueCalculator.Calculate(secretCode, guess);

            Assert.That(clues, Is.EqualTo(new[] { "Black", "None", "None", "None" }));
        }

        [Test]
        public void TestCalculateTwoBlackTwoWhiteMarksMixedClues()
        {
            var guess = new[] { "Blue", "Green", "Yellow", "Red" };

            var clues = ClueCalculator.Calculate(secretCode, guess);

            Assert.That(clues, Is.EqualTo(new[] { "Black", "Black", "White", "White" }));
        }

        [Test]
        public void TestCalculateFourEqualColoursOneMatchMarksSingleBlack()
        {
            var guess = new[] { "Blue", "Blue", "Blue", "Blue" };

            var clues = ClueCalculator.Calculate(secretCode, guess);

            Assert.That(clues, Is.EqualTo(new[] { "Black", "None", "None", "None" }));
        }

        [Test]
        public void TestCalculateReturnsFourClues()
        {
            var clues = ClueCalculator.Calculate(secretCode, secretCode);

            Assert.That(clues.Length, Is.EqualTo(CodeLength));
        }

        [Test]
        public void TestCalculateCalledTwiceReturnsSameClues()
        {
            var guess = new[] { "Red", "Red", "Red", "Red" };
            var first = ClueCalculator.Calculate(secretCode, guess);

            var second = ClueCalculator.Calculate(secretCode, guess);

            Assert.That(second, Is.EqualTo(first));
        }

        [Test]
        public void TestCalculateDoesNotModifySecretCode()
        {
            var secret = new[] { "Blue", "Green", "Red", "Yellow" };

            ClueCalculator.Calculate(secret, new[] { "Red", "Red", "Red", "Red" });

            Assert.That(secret, Is.EqualTo(new[] { "Blue", "Green", "Red", "Yellow" }));
        }

        [Test]
        public void TestCalculateNullSecretCodeThrowsNullReference()
        {
            Assert.Throws<NullReferenceException>(() => ClueCalculator.Calculate(null, secretCode));
        }

        [Test]
        public void TestCalculateNullGuessThrowsNullReference()
        {
            Assert.Throws<NullReferenceException>(() => ClueCalculator.Calculate(secretCode, null));
        }

        [Test]
        public void TestCalculateShortGuessThrowsIndexOutOfRange()
        {
            var shortGuess = new[] { "Blue", "Green", "Red" };

            Assert.Throws<IndexOutOfRangeException>(() => ClueCalculator.Calculate(secretCode, shortGuess));
        }

        [Test]
        public void TestIsExactMatchEmptyCluesReturnsTrue()
        {
            Assert.That(ClueCalculator.IsExactMatch(new string[0]), Is.True);
        }

        [Test]
        public void TestIsExactMatchNullCluesThrowsArgumentNull()
        {
            Assert.Throws<ArgumentNullException>(() => ClueCalculator.IsExactMatch(null));
        }
    }
}
