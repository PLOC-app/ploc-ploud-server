using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Ploc.Ploud.Api;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Ploc.Ploud.UnitTests.V2
{
    [TestClass]
    public class CellarChangeNotifierTests
    {
        private static readonly SyncSettings First = new SyncSettings("first", "first/cellar.co");

        private static readonly SyncSettings Second = new SyncSettings("second", "second/cellar.co");

        private FakeTimeProvider time;
        private FakeAccessService access;
        private CellarChangeNotifier notifier;

        [TestInitialize]
        public void TestInitialize()
        {
            this.time = new FakeTimeProvider();
            this.access = new FakeAccessService();
            this.notifier = new CellarChangeNotifier(this.access, this.time, NullLogger<CellarChangeNotifier>.Instance);
        }

        [TestMethod]
        public void NotificationWaitsForTheLastWrite()
        {
            this.notifier.Notify(First, "a");
            this.Advance(4);
            this.notifier.Notify(First, "b");
            this.Advance(4);
            Assert.AreEqual(0, this.access.Tokens.Count);

            this.Advance(1);
            CollectionAssert.AreEqual(new[] { "b" }, this.access.Tokens);

            this.Advance(60);
            Assert.AreEqual(1, this.access.Tokens.Count);
        }

        [TestMethod]
        public void ContinuousWritesAreNotifiedAfterThirtySeconds()
        {
            for (int i = 0; i < 30; i++)
            {
                this.notifier.Notify(First, "token");
                Assert.AreEqual(0, this.access.Tokens.Count, i.ToString());
                this.Advance(1);
            }

            Assert.AreEqual(1, this.access.Tokens.Count);

            this.notifier.Notify(First, "token");
            this.Advance(5);
            Assert.AreEqual(2, this.access.Tokens.Count);
        }

        [TestMethod]
        public void CellarsAreNotifiedSeparately()
        {
            this.notifier.Notify(First, "a");
            this.Advance(3);
            this.notifier.Notify(Second, "b");
            this.Advance(2);
            CollectionAssert.AreEqual(new[] { "a" }, this.access.Tokens);

            this.Advance(3);
            CollectionAssert.AreEqual(new[] { "a", "b" }, this.access.Tokens);
        }

        [TestMethod]
        [DataRow(PloudAccessStatus.Denied)]
        [DataRow(PloudAccessStatus.Unavailable)]
        [DataRow(null)]
        public void FailureDoesNotPreventTheNextNotification(PloudAccessStatus? status)
        {
            this.access.Status = status;
            this.notifier.Notify(First, "a");
            this.Advance(5);

            this.access.Status = PloudAccessStatus.Ok;
            this.notifier.Notify(First, "b");
            this.Advance(5);

            CollectionAssert.AreEqual(new[] { "a", "b" }, this.access.Tokens);
        }

        [TestMethod]
        public async Task StoppingSendsPendingNotificationsOnce()
        {
            await this.notifier.StartAsync(CancellationToken.None);
            this.notifier.Notify(First, "a");
            this.notifier.Notify(Second, "b");
            await this.notifier.StopAsync(CancellationToken.None);
            this.Advance(60);

            CollectionAssert.AreEquivalent(new[] { "a", "b" }, this.access.Tokens);
        }

        [TestMethod]
        public async Task FlushingSendsOnlyTheNotificationOfTheCellar()
        {
            this.notifier.Notify(First, "a");
            this.notifier.Notify(Second, "b");
            await this.notifier.FlushAsync(First);
            CollectionAssert.AreEqual(new[] { "a" }, this.access.Tokens);

            await this.notifier.FlushAsync(First);
            this.Advance(60);
            CollectionAssert.AreEqual(new[] { "a", "b" }, this.access.Tokens);
        }

        private void Advance(int seconds)
        {
            this.time.Advance(TimeSpan.FromSeconds(seconds));
        }

        private sealed class FakeAccessService : IPloudAccessService
        {
            public List<string> Tokens { get; } = new List<string>();

            public PloudAccessStatus? Status { get; set; } = PloudAccessStatus.Ok;

            public Task<PloudAccessStatus> NotifyCellarChangedAsync(string token)
            {
                this.Tokens.Add(token);

                return this.Status == null ? throw new InvalidOperationException() : Task.FromResult(this.Status.Value);
            }

            public Task<PloudAccessResult> AuthenticateAsync(string token, CancellationToken cancellationToken)
            {
                throw new NotSupportedException();
            }

            public Task<PloudAccessRenewal> RenewAsync(string token)
            {
                throw new NotSupportedException();
            }

            public Task<PloudAccessStatus> RevokeAsync(string token)
            {
                throw new NotSupportedException();
            }
        }
    }
}
