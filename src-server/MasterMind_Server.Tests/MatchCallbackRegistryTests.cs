using MasterMind_Server.Contracts;
using MasterMind_Server.Repositories.ClassHelpers;
using MasterMind_Server.Services.MatchHelpers;
using MasterMind_Server.Tests.TestSupport;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.ServiceModel;
using System.Threading;
using System.Threading.Tasks;

namespace MasterMind_Server.Tests
{
    [TestFixture]
    [NonParallelizable]
    public class MatchCallbackRegistryTests
    {
        private const int FirstRoomId = 910000;
        private const int TriesFirst = 3;
        private const int TriesSecond = 5;
        private const int OneTry = 1;
        private const int NoTries = 0;
        private const int OnePoint = 1;
        private const int PollIntervalMs = 20;

        private static readonly TimeSpan OneMinute = TimeSpan.FromMinutes(1);
        private static readonly TimeSpan PollTimeout = TimeSpan.FromSeconds(5);
        private static readonly TimeSpan NoCallbackTimeout = TimeSpan.FromMilliseconds(800);

        private static int lastRoomId = FirstRoomId;

        private int roomId;
        private string firstUser;
        private string secondUser;

        [SetUp]
        public void SetUp()
        {
            lastRoomId++;
            roomId = lastRoomId;
            firstUser = TestDataFactory.CreateUniqueUsername();
            secondUser = TestDataFactory.CreateUniqueUsername();
        }

        [TearDown]
        public void TearDown()
        {
            MatchCallbackRegistry.TryAbandonRound(roomId);
            MatchCallbackRegistry.TryCancelMatch(roomId);
            MatchCallbackRegistry.Remove(firstUser);
            MatchCallbackRegistry.Remove(secondUser);
            MatchConnectionWatch.Cancel(firstUser);
            MatchConnectionWatch.Cancel(secondUser);
        }

        [Test]
        public void TestSubscribeRegistersUser()
        {
            MatchCallbackRegistry.Subscribe(firstUser, new MatchCallbackProbe());

            Assert.That(MatchCallbackRegistry.IsSubscribed(firstUser), Is.True);
        }

        [Test]
        public void TestIsSubscribedUnknownUserReturnsFalse()
        {
            Assert.That(MatchCallbackRegistry.IsSubscribed(firstUser), Is.False);
        }

        [Test]
        public void TestIsSubscribedDifferentCaseReturnsTrue()
        {
            MatchCallbackRegistry.Subscribe(firstUser, new MatchCallbackProbe());

            Assert.That(MatchCallbackRegistry.IsSubscribed(firstUser.ToUpperInvariant()), Is.True);
        }

        [Test]
        public void TestSubscribeTwiceKeepsUserSubscribed()
        {
            MatchCallbackRegistry.Subscribe(firstUser, new MatchCallbackProbe());
            MatchCallbackRegistry.Subscribe(firstUser, new MatchCallbackProbe());

            Assert.That(MatchCallbackRegistry.IsSubscribed(firstUser), Is.True);
        }

        [Test]
        public void TestSubscribeNullUsernameThrowsArgumentNull()
        {
            Assert.Throws<ArgumentNullException>(
                () => MatchCallbackRegistry.Subscribe(null, new MatchCallbackProbe()));
        }

        [Test]
        public void TestUnsubscribeMatchingCallbackReturnsTrue()
        {
            var probe = new MatchCallbackProbe();
            MatchCallbackRegistry.Subscribe(firstUser, probe);

            Assert.That(MatchCallbackRegistry.Unsubscribe(firstUser, probe), Is.True);
        }

        [Test]
        public void TestUnsubscribeMatchingCallbackRemovesUser()
        {
            var probe = new MatchCallbackProbe();
            MatchCallbackRegistry.Subscribe(firstUser, probe);
            MatchCallbackRegistry.Unsubscribe(firstUser, probe);

            Assert.That(MatchCallbackRegistry.IsSubscribed(firstUser), Is.False);
        }

        [Test]
        public void TestUnsubscribeDifferentCallbackReturnsFalse()
        {
            MatchCallbackRegistry.Subscribe(firstUser, new MatchCallbackProbe());

            Assert.That(MatchCallbackRegistry.Unsubscribe(firstUser, new MatchCallbackProbe()), Is.False);
        }

        [Test]
        public void TestUnsubscribeDifferentCallbackKeepsUser()
        {
            MatchCallbackRegistry.Subscribe(firstUser, new MatchCallbackProbe());
            MatchCallbackRegistry.Unsubscribe(firstUser, new MatchCallbackProbe());

            Assert.That(MatchCallbackRegistry.IsSubscribed(firstUser), Is.True);
        }

        [Test]
        public void TestUnsubscribeOldCallbackAfterReplacementKeepsNewOne()
        {
            var oldProbe = new MatchCallbackProbe();
            MatchCallbackRegistry.Subscribe(firstUser, oldProbe);
            MatchCallbackRegistry.Subscribe(firstUser, new MatchCallbackProbe());

            Assert.That(MatchCallbackRegistry.Unsubscribe(firstUser, oldProbe), Is.False);
        }

        [Test]
        public void TestUnsubscribeUnknownUserReturnsFalse()
        {
            Assert.That(MatchCallbackRegistry.Unsubscribe(firstUser, new MatchCallbackProbe()), Is.False);
        }

        [Test]
        public void TestRemoveSubscribedUserUnsubscribesIt()
        {
            MatchCallbackRegistry.Subscribe(firstUser, new MatchCallbackProbe());
            MatchCallbackRegistry.Remove(firstUser);

            Assert.That(MatchCallbackRegistry.IsSubscribed(firstUser), Is.False);
        }

        [Test]
        public void TestRemoveUnknownUserDoesNotThrow()
        {
            Assert.DoesNotThrow(() => MatchCallbackRegistry.Remove(firstUser));
        }

        [Test]
        public void TestGetRoundUnknownRoomReturnsNull()
        {
            Assert.That(MatchCallbackRegistry.GetRound(roomId), Is.Null);
        }

        [Test]
        public void TestGetMatchUnknownRoomReturnsNull()
        {
            Assert.That(MatchCallbackRegistry.GetMatch(roomId), Is.Null);
        }

        [Test]
        public void TestOpenRoundCreatesRound()
        {
            MatchCallbackRegistry.OpenRound(roomId);

            Assert.That(MatchCallbackRegistry.GetRound(roomId), Is.Not.Null);
        }

        [Test]
        public void TestOpenRoundTwiceReplacesRound()
        {
            MatchCallbackRegistry.OpenRound(roomId);
            var first = MatchCallbackRegistry.GetRound(roomId);

            MatchCallbackRegistry.OpenRound(roomId);

            Assert.That(MatchCallbackRegistry.GetRound(roomId), Is.Not.SameAs(first));
        }

        [Test]
        public void TestStartMatchCreatesMatch()
        {
            MatchCallbackRegistry.StartMatch(roomId);

            Assert.That(MatchCallbackRegistry.GetMatch(roomId), Is.Not.Null);
        }

        [Test]
        public void TestStartMatchTwiceReplacesMatch()
        {
            MatchCallbackRegistry.StartMatch(roomId);
            var first = MatchCallbackRegistry.GetMatch(roomId);

            MatchCallbackRegistry.StartMatch(roomId);

            Assert.That(MatchCallbackRegistry.GetMatch(roomId), Is.Not.SameAs(first));
        }

        [Test]
        public void TestRestoreMatchPlacesSameInstance()
        {
            var match = new MatchState();

            MatchCallbackRegistry.RestoreMatch(roomId, match);

            Assert.That(MatchCallbackRegistry.GetMatch(roomId), Is.SameAs(match));
        }

        [Test]
        public void TestRestoreRoundRunningClockIsReported()
        {
            var record = new MatchRoundRecord
            {
                StartedAtUtc = DateTime.UtcNow,
                DeadlineUtc = DateTime.UtcNow.Add(OneMinute)
            };
            var info = BuildInfo();

            MatchCallbackRegistry.RestoreRound(roomId, RoundState.Restore(record, info));

            Assert.That(MatchCallbackRegistry.IsClockRunning(roomId), Is.True);
        }

        [Test]
        public void TestIsClockRunningWithoutRoundReturnsFalse()
        {
            Assert.That(MatchCallbackRegistry.IsClockRunning(roomId), Is.False);
        }

        [Test]
        public void TestGetRemainingMsWithoutRoundReturnsZero()
        {
            Assert.That(MatchCallbackRegistry.GetRemainingMs(roomId), Is.EqualTo(0));
        }

        [Test]
        public void TestTryStartClockWithoutRoundReturnsFalse()
        {
            Assert.That(MatchCallbackRegistry.TryStartClock(roomId, firstUser, OneMinute), Is.False);
        }

        [Test]
        public void TestTryStartClockSecondPlayerReturnsTrue()
        {
            OpenRoundWithClockReady();

            Assert.That(MatchCallbackRegistry.TryStartClock(roomId, secondUser, OneMinute), Is.True);
        }

        [Test]
        public void TestTryStartClockBothPlayersMakesClockRunning()
        {
            OpenRoundWithClockReady();
            MatchCallbackRegistry.TryStartClock(roomId, secondUser, OneMinute);

            Assert.That(MatchCallbackRegistry.IsClockRunning(roomId), Is.True);
        }

        [Test]
        public void TestSolveFirstWithoutRoundIsPending()
        {
            var result = MatchCallbackRegistry.SolveFirst(roomId, Progress(firstUser, OneTry, true), secondUser);

            Assert.That(RoundState.IsPending(result), Is.True);
        }

        [Test]
        public void TestExpireRoundWithoutRoundIsPending()
        {
            var result = MatchCallbackRegistry.ExpireRound(roomId, firstUser, secondUser);

            Assert.That(RoundState.IsPending(result), Is.True);
        }

        [Test]
        public void TestCountTryWithoutRoundReturnsZero()
        {
            Assert.That(MatchCallbackRegistry.CountTry(roomId, firstUser), Is.EqualTo(NoTries));
        }

        [Test]
        public void TestCountTryWithinRoundReturnsOne()
        {
            MatchCallbackRegistry.OpenRound(roomId);

            Assert.That(MatchCallbackRegistry.CountTry(roomId, firstUser), Is.EqualTo(OneTry));
        }

        [Test]
        public void TestRecordFinishWithoutRoundIsPending()
        {
            var result = MatchCallbackRegistry.RecordFinish(roomId, Progress(firstUser, OneTry, true));

            Assert.That(RoundState.IsPending(result), Is.True);
        }

        [Test]
        public void TestRecordFinishBothPlayersResolvesRound()
        {
            MatchCallbackRegistry.OpenRound(roomId);
            MatchCallbackRegistry.RecordFinish(roomId, Progress(firstUser, TriesFirst, true));

            var result = MatchCallbackRegistry.RecordFinish(roomId, Progress(secondUser, TriesSecond, true));

            Assert.That(result.WinnerUsername, Is.EqualTo(firstUser));
        }

        [Test]
        public void TestApplyRoundOutcomeWithoutMatchCreatesMatch()
        {
            MatchCallbackRegistry.ApplyRoundOutcome(roomId, WinnerResult(firstUser));

            Assert.That(MatchCallbackRegistry.GetMatch(roomId), Is.Not.Null);
        }

        [Test]
        public void TestApplyRoundOutcomeWinnerScoresPoint()
        {
            var result = WinnerResult(firstUser);

            MatchCallbackRegistry.ApplyRoundOutcome(roomId, result);

            Assert.That(result.Scores[0].Points, Is.EqualTo(OnePoint));
        }

        [Test]
        public void TestApplyRoundOutcomeReturnsBestTries()
        {
            var bestTries = MatchCallbackRegistry.ApplyRoundOutcome(roomId, WinnerResult(firstUser));

            Assert.That(bestTries[firstUser], Is.EqualTo(TriesFirst));
        }

        [Test]
        public void TestTryAbandonRoundOpenRoundReturnsTrue()
        {
            MatchCallbackRegistry.OpenRound(roomId);

            Assert.That(MatchCallbackRegistry.TryAbandonRound(roomId), Is.True);
        }

        [Test]
        public void TestTryAbandonRoundRemovesRound()
        {
            MatchCallbackRegistry.OpenRound(roomId);
            MatchCallbackRegistry.TryAbandonRound(roomId);

            Assert.That(MatchCallbackRegistry.GetRound(roomId), Is.Null);
        }

        [Test]
        public void TestTryAbandonRoundWithoutRoundReturnsFalse()
        {
            Assert.That(MatchCallbackRegistry.TryAbandonRound(roomId), Is.False);
        }

        [Test]
        public void TestTryAbandonRoundResolvedRoundReturnsFalse()
        {
            ResolveRound();

            Assert.That(MatchCallbackRegistry.TryAbandonRound(roomId), Is.False);
        }

        [Test]
        public void TestTryAbandonRoundResolvedRoundStillRemovesRound()
        {
            ResolveRound();
            MatchCallbackRegistry.TryAbandonRound(roomId);

            Assert.That(MatchCallbackRegistry.GetRound(roomId), Is.Null);
        }

        [Test]
        public void TestTryAbandonRoundCalledTwiceReturnsFalse()
        {
            MatchCallbackRegistry.OpenRound(roomId);
            MatchCallbackRegistry.TryAbandonRound(roomId);

            Assert.That(MatchCallbackRegistry.TryAbandonRound(roomId), Is.False);
        }

        [Test]
        public void TestTryCancelMatchOpenRoundReturnsTrue()
        {
            MatchCallbackRegistry.StartMatch(roomId);
            MatchCallbackRegistry.OpenRound(roomId);

            Assert.That(MatchCallbackRegistry.TryCancelMatch(roomId), Is.True);
        }

        [Test]
        public void TestTryCancelMatchRemovesMatch()
        {
            MatchCallbackRegistry.StartMatch(roomId);
            MatchCallbackRegistry.OpenRound(roomId);
            MatchCallbackRegistry.TryCancelMatch(roomId);

            Assert.That(MatchCallbackRegistry.GetMatch(roomId), Is.Null);
        }

        [Test]
        public void TestTryCancelMatchRemovesRound()
        {
            MatchCallbackRegistry.StartMatch(roomId);
            MatchCallbackRegistry.OpenRound(roomId);
            MatchCallbackRegistry.TryCancelMatch(roomId);

            Assert.That(MatchCallbackRegistry.GetRound(roomId), Is.Null);
        }

        [Test]
        public void TestTryCancelMatchWithoutRoundReturnsFalse()
        {
            Assert.That(MatchCallbackRegistry.TryCancelMatch(roomId), Is.False);
        }

        [Test]
        public void TestTryCancelMatchResolvedRoundReturnsFalse()
        {
            ResolveRound();

            Assert.That(MatchCallbackRegistry.TryCancelMatch(roomId), Is.False);
        }

        [Test]
        public void TestNotifyRegisteredCallbackInvokesIt()
        {
            var probe = new MatchCallbackProbe();
            MatchCallbackRegistry.Subscribe(firstUser, probe);

            MatchCallbackRegistry.Notify(firstUser, callback => callback.OnOpponentAbandonedCallback(secondUser));

            Assert.That(probe.WaitForOpponentAbandoned(TestDataFactory.CallbackTimeout), Is.True);
        }

        [Test]
        public void TestNotifyRegisteredCallbackReceivesPayload()
        {
            var probe = new MatchCallbackProbe();
            MatchCallbackRegistry.Subscribe(firstUser, probe);
            MatchCallbackRegistry.Notify(firstUser, callback => callback.OnOpponentAbandonedCallback(secondUser));
            probe.WaitForOpponentAbandoned(TestDataFactory.CallbackTimeout);

            Assert.That(probe.LastAbandonedUsername, Is.EqualTo(secondUser));
        }

        [Test]
        public void TestNotifyUnsubscribedUserDoesNotThrow()
        {
            Assert.DoesNotThrow(() => MatchCallbackRegistry.Notify(
                firstUser, callback => callback.OnOpponentAbandonedCallback(secondUser)));
        }

        [Test]
        public void TestNotifyNullUsernameDoesNotThrow()
        {
            Assert.DoesNotThrow(() => MatchCallbackRegistry.Notify(
                null, callback => callback.OnOpponentAbandonedCallback(secondUser)));
        }

        [Test]
        public void TestNotifyWhitespaceUsernameDoesNotThrow()
        {
            Assert.DoesNotThrow(() => MatchCallbackRegistry.Notify(
                "  ", callback => callback.OnOpponentAbandonedCallback(secondUser)));
        }

        [Test]
        public void TestNotifyAfterUnsubscribeIsNotInvoked()
        {
            var probe = new MatchCallbackProbe();
            MatchCallbackRegistry.Subscribe(firstUser, probe);
            MatchCallbackRegistry.Unsubscribe(firstUser, probe);

            MatchCallbackRegistry.Notify(firstUser, callback => callback.OnOpponentAbandonedCallback(secondUser));

            Assert.That(probe.WaitForOpponentAbandoned(NoCallbackTimeout), Is.False);
        }

        [Test]
        public void TestNotifyCommunicationFailureUnsubscribesUser()
        {
            SubscribeFaulting(new CommunicationException("channel failure"));

            MatchCallbackRegistry.Notify(firstUser, callback => callback.OnOpponentAbandonedCallback(secondUser));

            Assert.That(WaitUntilUnsubscribed(firstUser), Is.True);
        }

        [Test]
        public void TestNotifyObjectDisposedFailureUnsubscribesUser()
        {
            SubscribeFaulting(new ObjectDisposedException("channel"));

            MatchCallbackRegistry.Notify(firstUser, callback => callback.OnOpponentAbandonedCallback(secondUser));

            Assert.That(WaitUntilUnsubscribed(firstUser), Is.True);
        }

        [Test]
        public void TestNotifyTimeoutFailureUnsubscribesUser()
        {
            SubscribeFaulting(new TimeoutException("callback timeout"));

            MatchCallbackRegistry.Notify(firstUser, callback => callback.OnOpponentAbandonedCallback(secondUser));

            Assert.That(WaitUntilUnsubscribed(firstUser), Is.True);
        }

        [Test]
        public async Task TestNotifyUnexpectedExceptionKeepsUserSubscribed()
        {
            SubscribeFaulting(new InvalidOperationException("unexpected"));

            MatchCallbackRegistry.Notify(firstUser, callback => callback.OnOpponentAbandonedCallback(secondUser));
            await Task.Delay(NoCallbackTimeout);

            Assert.That(MatchCallbackRegistry.IsSubscribed(firstUser), Is.True);
        }

        private void OpenRoundWithClockReady()
        {
            var record = new MatchRoundRecord();
            MatchCallbackRegistry.RestoreRound(roomId, RoundState.Restore(record, BuildInfo()));
            MatchCallbackRegistry.TryStartClock(roomId, firstUser, OneMinute);
        }

        private void ResolveRound()
        {
            MatchCallbackRegistry.OpenRound(roomId);
            MatchCallbackRegistry.RecordFinish(roomId, Progress(firstUser, TriesFirst, true));
            MatchCallbackRegistry.RecordFinish(roomId, Progress(secondUser, TriesSecond, true));
        }

        private void SubscribeFaulting(Exception failure)
        {
            MatchCallbackRegistry.Subscribe(firstUser, new FaultingCallback(failure));
        }

        private bool WaitUntilUnsubscribed(string username)
        {
            var deadline = DateTime.UtcNow + PollTimeout;
            while (MatchCallbackRegistry.IsSubscribed(username))
            {
                if (DateTime.UtcNow > deadline)
                {
                    return false;
                }

                Thread.Sleep(PollIntervalMs);
            }

            return true;
        }

        private MatchRoomInfo BuildInfo()
        {
            return new MatchRoomInfo { PlayerOneUsername = firstUser, PlayerTwoUsername = secondUser };
        }

        private static OpponentProgress Progress(string username, int tries, bool solved)
        {
            return new OpponentProgress { Username = username, TriesUsed = tries, Solved = solved };
        }

        private RoundResult WinnerResult(string winner)
        {
            return new RoundResult
            {
                WinnerUsername = winner,
                Players = new[]
                {
                    Progress(winner, TriesFirst, true),
                    Progress(secondUser, NoTries, false)
                }
            };
        }

        private sealed class FaultingCallback : IMatchCallbackService
        {
            private readonly Exception failure;

            public FaultingCallback(Exception failure)
            {
                this.failure = failure;
            }

            public void OnOpponentFinishedCallback(OpponentProgress progress)
            {
                throw failure;
            }

            public void OnRoundResolvedCallback(RoundResult result)
            {
                throw failure;
            }

            public void OnOpponentAbandonedCallback(string username)
            {
                throw failure;
            }

            public void OnOpponentConnectionLostCallback(string username)
            {
                throw failure;
            }

            public void OnTimeTrialStartedCallback(int remainingMs)
            {
                throw failure;
            }
        }
    }
}
