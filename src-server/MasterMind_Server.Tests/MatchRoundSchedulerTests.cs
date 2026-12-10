using MasterMind_Server.Services.MatchHelpers;
using NUnit.Framework;
using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;

namespace MasterMind_Server.Tests
{
    [TestFixture]
    [NonParallelizable]
    public class MatchRoundSchedulerTests
    {
        private const int FirstRoomId = 920000;
        private const int PollIntervalMs = 20;
        private const string FirstTag = "first";
        private const string SecondTag = "second";
        private const string OtherRoomTag = "other";

        private static readonly TimeSpan ShortDelay = TimeSpan.FromMilliseconds(50);
        private static readonly TimeSpan LongDelay = TimeSpan.FromMinutes(1);
        private static readonly TimeSpan NegativeDelay = TimeSpan.FromMilliseconds(-5);
        private static readonly TimeSpan PollTimeout = TimeSpan.FromSeconds(5);
        private static readonly TimeSpan SettleWindow = TimeSpan.FromMilliseconds(300);

        private static int lastRoomId = FirstRoomId;

        private ConcurrentQueue<string> events;
        private int roomId;

        [SetUp]
        public void SetUp()
        {
            lastRoomId += 2;
            roomId = lastRoomId;
            events = new ConcurrentQueue<string>();
        }

        [TearDown]
        public void TearDown()
        {
            MatchRoundScheduler.Cancel(roomId);
            MatchRoundScheduler.Cancel(roomId + 1);
        }

        [Test]
        public void TestStartFiresCallbackAfterDelay()
        {
            MatchRoundScheduler.Start(roomId, ShortDelay, id => events.Enqueue(FirstTag));

            Assert.That(WaitUntilAny(), Is.True);
        }

        [Test]
        public void TestStartPassesRoomIdToCallback()
        {
            MatchRoundScheduler.Start(roomId, ShortDelay, id => events.Enqueue(id.ToString()));
            WaitUntilAny();

            Assert.That(events.ToArray(), Is.EqualTo(new[] { roomId.ToString() }));
        }

        [Test]
        public async Task TestStartWithLongDelayDoesNotFireImmediately()
        {
            MatchRoundScheduler.Start(roomId, LongDelay, id => events.Enqueue(FirstTag));
            await Task.Delay(SettleWindow);

            Assert.That(events.IsEmpty, Is.True);
        }

        [Test]
        public async Task TestCancelBeforeDelayPreventsCallback()
        {
            MatchRoundScheduler.Start(roomId, ShortDelay, id => events.Enqueue(FirstTag));
            MatchRoundScheduler.Cancel(roomId);
            await Task.Delay(SettleWindow);

            Assert.That(events.IsEmpty, Is.True);
        }

        [Test]
        public void TestCancelUnknownRoomDoesNotThrow()
        {
            Assert.DoesNotThrow(() => MatchRoundScheduler.Cancel(roomId));
        }

        [Test]
        public void TestCancelTwiceDoesNotThrow()
        {
            MatchRoundScheduler.Start(roomId, LongDelay, id => events.Enqueue(FirstTag));
            MatchRoundScheduler.Cancel(roomId);

            Assert.DoesNotThrow(() => MatchRoundScheduler.Cancel(roomId));
        }

        [Test]
        public async Task TestStartSameRoomTwiceFiresOnlyLatestCallback()
        {
            MatchRoundScheduler.Start(roomId, ShortDelay, id => events.Enqueue(FirstTag));
            MatchRoundScheduler.Start(roomId, ShortDelay, id => events.Enqueue(SecondTag));
            WaitUntilAny();
            await Task.Delay(SettleWindow);

            Assert.That(events.ToArray(), Is.EqualTo(new[] { SecondTag }));
        }

        [Test]
        public async Task TestCancelOneRoomKeepsOtherRoomFiring()
        {
            MatchRoundScheduler.Start(roomId, ShortDelay, id => events.Enqueue(FirstTag));
            MatchRoundScheduler.Start(roomId + 1, ShortDelay, id => events.Enqueue(OtherRoomTag));
            MatchRoundScheduler.Cancel(roomId);
            WaitUntilAny();
            await Task.Delay(SettleWindow);

            Assert.That(events.ToArray(), Is.EqualTo(new[] { OtherRoomTag }));
        }

        [Test]
        public void TestStartNegativeDelayThrowsArgumentOutOfRange()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => MatchRoundScheduler.Start(roomId, NegativeDelay, id => events.Enqueue(FirstTag)));
        }

        private bool WaitUntilAny()
        {
            var deadline = DateTime.UtcNow + PollTimeout;
            while (events.IsEmpty)
            {
                if (DateTime.UtcNow > deadline)
                {
                    return false;
                }

                Thread.Sleep(PollIntervalMs);
            }

            return true;
        }
    }
}
