using MasterMind_Server.Data;
using MasterMind_Server.Repositories.ClassHelpers;
using MasterMind_Server.Tests.TestSupport;
using NUnit.Framework;
using System;
using System.Linq;
using PlayerEntity = MasterMind_Server.Data.Player;

namespace MasterMind_Server.Tests
{
    [TestFixture]
    [NonParallelizable]
    public class ReportBlockPolicyTests
    {
        private const int ReportLimit = 5;

        private static readonly TimeSpan Tolerance = TimeSpan.FromMinutes(1);

        private PlayerEntity reported;
        private PlayerEntity reporter;

        [SetUp]
        public void SetUp()
        {
            TestDatabase.CleanupTestData();
            reported = TestDataFactory.CreatePlayer();
            reporter = TestDataFactory.CreatePlayer();
        }

        [TearDown]
        public void TearDown()
        {
            TestDatabase.CleanupTestData();
        }

        [Test]
        public void TestIsBlockedFiveReportsReturnsTrue()
        {
            SeedReports(ReportLimit);

            Assert.That(IsBlocked(), Is.True);
        }

        [Test]
        public void TestIsBlockedFiveReportsSetsBlockedUntil()
        {
            SeedReports(ReportLimit);
            IsBlocked();

            Assert.That(GetBlockedUntil(), Is.Not.Null);
        }

        [Test]
        public void TestIsBlockedFourReportsReturnsFalse()
        {
            SeedReports(ReportLimit - 1);

            Assert.That(IsBlocked(), Is.False);
        }

        [Test]
        public void TestIsBlockedSixReportsReturnsTrue()
        {
            SeedReports(ReportLimit + 1);

            Assert.That(IsBlocked(), Is.True);
        }

        [Test]
        public void TestIsBlockedNoReportsReturnsFalse()
        {
            Assert.That(IsBlocked(), Is.False);
        }

        [Test]
        public void TestIsBlockedFutureBlockReturnsTrue()
        {
            TestDatabase.SetBlockedUntil(reported.player_id, DateTime.UtcNow.AddMinutes(30));

            Assert.That(IsBlocked(), Is.True);
        }

        [Test]
        public void TestIsBlockedExpiredBlockReturnsFalse()
        {
            ExpireBlock(ReportLimit);

            Assert.That(IsBlocked(), Is.False);
        }

        [Test]
        public void TestIsBlockedExpiredBlockDeletesAllReports()
        {
            ExpireBlock(ReportLimit);
            IsBlocked();

            Assert.That(TestDatabase.CountReportsAgainst(reported.player_id), Is.EqualTo(0));
        }

        [Test]
        public void TestIsBlockedExpiredBlockClearsBlockedUntil()
        {
            ExpireBlock(ReportLimit);
            IsBlocked();

            Assert.That(GetBlockedUntil(), Is.Null);
        }

        [Test]
        public void TestIsBlockedCalledAfterExpiredBlockReturnsFalseAgain()
        {
            ExpireBlock(ReportLimit);
            IsBlocked();

            Assert.That(IsBlocked(), Is.False);
        }

        [Test]
        public void TestIsBlockedCalledTwiceKeepsBlockedUntil()
        {
            SeedReports(ReportLimit);
            IsBlocked();
            var first = GetBlockedUntil();
            IsBlocked();

            Assert.That(GetBlockedUntil(), Is.EqualTo(first));
        }

        [Test]
        public void TestIsBlockedUnknownPlayerReturnsFalse()
        {
            Assert.That(IsBlocked(TestDataFactory.InvalidPlayerId), Is.False);
        }

        [Test]
        public void TestIsBlockedZeroIdReturnsFalse()
        {
            Assert.That(IsBlocked(0), Is.False);
        }

        [Test]
        public void TestIsBlockedNegativeIdReturnsFalse()
        {
            Assert.That(IsBlocked(-1), Is.False);
        }

        [Test]
        public void TestStartBlockIfLimitReachedFiveReportsBlocksForOneHour()
        {
            SeedReports(ReportLimit);
            StartBlock();

            Assert.That(GetBlockedUntil(), Is.EqualTo(DateTime.UtcNow.AddHours(1)).Within(Tolerance));
        }

        [Test]
        public void TestStartBlockIfLimitReachedFourReportsDoesNothing()
        {
            SeedReports(ReportLimit - 1);
            StartBlock();

            Assert.That(GetBlockedUntil(), Is.Null);
        }

        [Test]
        public void TestStartBlockIfLimitReachedAlreadyBlockedKeepsBlockedUntil()
        {
            var existing = DateTime.UtcNow.AddMinutes(10);
            TestDatabase.SetBlockedUntil(reported.player_id, existing);
            SeedReports(ReportLimit);
            StartBlock();

            Assert.That(GetBlockedUntil(), Is.EqualTo(existing).Within(Tolerance));
        }

        [Test]
        public void TestMaxReportsBeforeBlockIsFive()
        {
            Assert.That(ReportBlockPolicy.MaxReportsBeforeBlock, Is.EqualTo(ReportLimit));
        }

        private bool IsBlocked()
        {
            return IsBlocked(reported.player_id);
        }

        private static bool IsBlocked(int playerId)
        {
            using (var context = new MasterMindEntities(true))
            {
                return ReportBlockPolicy.IsBlocked(context, playerId);
            }
        }

        private void StartBlock()
        {
            using (var context = new MasterMindEntities(true))
            {
                var player = context.Player.First(p => p.player_id == reported.player_id);
                ReportBlockPolicy.StartBlockIfLimitReached(context, player);
            }
        }

        private void SeedReports(int count)
        {
            TestDatabase.SeedReports(reported.player_id, reporter.player_id, count);
        }

        private void ExpireBlock(int reportCount)
        {
            SeedReports(reportCount);
            TestDatabase.SetBlockedUntil(reported.player_id, DateTime.UtcNow.AddMinutes(-1));
        }

        private DateTime? GetBlockedUntil()
        {
            return TestDatabase.GetPlayerByUsername(reported.username).blocked_until;
        }
    }
}
