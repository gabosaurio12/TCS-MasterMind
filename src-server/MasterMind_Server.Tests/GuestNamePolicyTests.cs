using MasterMind_Server.Repositories.ClassHelpers;
using NUnit.Framework;

namespace MasterMind_Server.Tests
{
    [TestFixture]
    public class GuestNamePolicyTests
    {
        private const string Name = "Guest123";
        private const byte OnlineValue = 1;
        private const int LongNameLength = 500;

        [Test]
        public void TestIsValidNormalNameReturnsTrue()
        {
            Assert.That(GuestNamePolicy.IsValid("Guest123"), Is.True);
        }

        [Test]
        public void TestIsValidSingleCharacterReturnsTrue()
        {
            Assert.That(GuestNamePolicy.IsValid("a"), Is.True);
        }

        [Test]
        public void TestIsValidSymbolsAndDigitsReturnsTrue()
        {
            Assert.That(GuestNamePolicy.IsValid("x_1-2"), Is.True);
        }

        [Test]
        public void TestIsValidUnicodeLetterReturnsTrue()
        {
            Assert.That(GuestNamePolicy.IsValid("ni\u00F1o"), Is.True);
        }

        [Test]
        public void TestIsValidVeryLongNameReturnsTrue()
        {
            Assert.That(GuestNamePolicy.IsValid(new string('a', LongNameLength)), Is.True);
        }

        [Test]
        public void TestIsValidNullReturnsFalse()
        {
            Assert.That(GuestNamePolicy.IsValid(null), Is.False);
        }

        [Test]
        public void TestIsValidEmptyReturnsFalse()
        {
            Assert.That(GuestNamePolicy.IsValid(string.Empty), Is.False);
        }

        [Test]
        public void TestIsValidOnlySpacesReturnsFalse()
        {
            Assert.That(GuestNamePolicy.IsValid("   "), Is.False);
        }

        [Test]
        public void TestIsValidLeadingSpaceReturnsFalse()
        {
            Assert.That(GuestNamePolicy.IsValid(" guest"), Is.False);
        }

        [Test]
        public void TestIsValidMiddleSpaceReturnsFalse()
        {
            Assert.That(GuestNamePolicy.IsValid("gu est"), Is.False);
        }

        [Test]
        public void TestIsValidTrailingSpaceReturnsFalse()
        {
            Assert.That(GuestNamePolicy.IsValid("guest "), Is.False);
        }

        [Test]
        public void TestIsValidTabReturnsFalse()
        {
            Assert.That(GuestNamePolicy.IsValid("gu\test"), Is.False);
        }

        [Test]
        public void TestIsValidNewLineReturnsFalse()
        {
            Assert.That(GuestNamePolicy.IsValid("gu\nest"), Is.False);
        }

        [Test]
        public void TestIsValidNonBreakingSpaceReturnsFalse()
        {
            Assert.That(GuestNamePolicy.IsValid("gu\u00A0est"), Is.False);
        }

        [Test]
        public void TestBuildGuestKeepsUsername()
        {
            Assert.That(GuestNamePolicy.BuildGuest(Name, OnlineValue).username, Is.EqualTo(Name));
        }

        [Test]
        public void TestBuildGuestMarksGuestFlag()
        {
            Assert.That(GuestNamePolicy.BuildGuest(Name, OnlineValue).is_guest, Is.True);
        }

        [Test]
        public void TestBuildGuestUsesGivenOnlineValue()
        {
            Assert.That(GuestNamePolicy.BuildGuest(Name, OnlineValue).is_online, Is.EqualTo(OnlineValue));
        }

        [Test]
        public void TestBuildGuestEmailHasGuestPrefix()
        {
            Assert.That(GuestNamePolicy.BuildGuest(Name, OnlineValue).email, Does.StartWith("guest_"));
        }

        [Test]
        public void TestBuildGuestEmailHasInvalidDomain()
        {
            Assert.That(GuestNamePolicy.BuildGuest(Name, OnlineValue).email, Does.EndWith("@guest.invalid"));
        }

        [Test]
        public void TestBuildGuestPasswordIsNotEmpty()
        {
            Assert.That(GuestNamePolicy.BuildGuest(Name, OnlineValue).password, Is.Not.Empty);
        }

        [Test]
        public void TestBuildGuestSameNameTwiceGeneratesDifferentEmails()
        {
            var first = GuestNamePolicy.BuildGuest(Name, OnlineValue);
            var second = GuestNamePolicy.BuildGuest(Name, OnlineValue);

            Assert.That(second.email, Is.Not.EqualTo(first.email));
        }

        [Test]
        public void TestBuildGuestSameNameTwiceGeneratesDifferentPasswords()
        {
            var first = GuestNamePolicy.BuildGuest(Name, OnlineValue);
            var second = GuestNamePolicy.BuildGuest(Name, OnlineValue);

            Assert.That(second.password, Is.Not.EqualTo(first.password));
        }
    }
}
