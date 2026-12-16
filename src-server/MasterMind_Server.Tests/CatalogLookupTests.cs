using MasterMind_Server.Exceptions;
using MasterMind_Server.Repositories.ClassHelpers;
using NUnit.Framework;

namespace MasterMind_Server.Tests
{
    [TestFixture]
    public class CatalogLookupTests
    {
        private const string CatalogName = "DifficultiesCatalog";
        private const string Value = "Foo";

        [Test]
        public void TestRequireMissingEntryThrowsCatalogError()
        {
            Assert.That(
                () => CatalogLookup.Require<string>(null, CatalogName, Value),
                Throws.InvalidOperationException.With.Message.EqualTo(ErrorMessages.CatalogError.ToString()));
        }

        [Test]
        public void TestRequireExistingEntryReturnsEntry()
        {
            const string entry = "Easy";

            Assert.That(CatalogLookup.Require(entry, CatalogName, Value), Is.EqualTo(entry));
        }

        [Test]
        public void TestRequireKnownNameUnknownNameThrowsCatalogError()
        {
            Assert.That(
                () => CatalogLookup.RequireKnownName(CatalogName, Value, CatalogLookup.Difficulties),
                Throws.InvalidOperationException.With.Message.EqualTo(ErrorMessages.CatalogError.ToString()));
        }

        [Test]
        public void TestRequireKnownNameKnownNameDoesNotThrow()
        {
            Assert.That(
                () => CatalogLookup.RequireKnownName(CatalogName, "Hard", CatalogLookup.Difficulties),
                Throws.Nothing);
        }

        [Test]
        public void TestIsKnownValueKnownValueWithSpacesReturnsTrue()
        {
            Assert.That(CatalogLookup.IsKnownValue("  TimeTrial ", CatalogLookup.GameModes), Is.True);
        }

        [Test]
        public void TestIsKnownValueUnknownValueReturnsFalse()
        {
            Assert.That(CatalogLookup.IsKnownValue(Value, CatalogLookup.GameModes), Is.False);
        }

        [Test]
        public void TestIsKnownValueBlankValueReturnsFalse()
        {
            Assert.That(CatalogLookup.IsKnownValue("   ", CatalogLookup.Difficulties), Is.False);
        }
    }
}
