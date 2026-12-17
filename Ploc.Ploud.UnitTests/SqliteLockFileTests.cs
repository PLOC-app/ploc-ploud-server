using Microsoft.VisualStudio.TestTools.UnitTesting;
using Ploc.Ploud.Library;
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Ploc.Ploud.UnitTests
{
    [TestClass]
    public class SqliteLockFileTests
    {
        private string lockFilePath;

        [TestInitialize]
        public void TestInitialize()
        {
            this.lockFilePath = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".plock");
        }

        [TestCleanup]
        public void TestCleanup()
        {
            if (File.Exists(this.lockFilePath))
            {
                File.Delete(this.lockFilePath);
            }
        }

        [TestMethod]
        public void LockShouldCreateFileAndUnlockShouldRemoveIt()
        {
            SqliteLockFile lockFile = new SqliteLockFile(this.lockFilePath);

            Assert.IsTrue(lockFile.Lock());
            Assert.IsTrue(File.Exists(this.lockFilePath));

            lockFile.Unlock();

            Assert.IsFalse(File.Exists(this.lockFilePath));
        }

        [TestMethod]
        public void SecondInstanceShouldNotAcquireHeldLock()
        {
            SqliteLockFile first = new SqliteLockFile(this.lockFilePath);
            SqliteLockFile second = new SqliteLockFile(this.lockFilePath);

            Assert.IsTrue(first.Lock());

            try
            {
                Assert.IsFalse(second.Lock(TimeSpan.FromMilliseconds(300)));
            }
            finally
            {
                first.Unlock();
            }
        }

        [TestMethod]
        public void SecondInstanceShouldAcquireLockAfterRelease()
        {
            SqliteLockFile first = new SqliteLockFile(this.lockFilePath);
            SqliteLockFile second = new SqliteLockFile(this.lockFilePath);

            Assert.IsTrue(first.Lock());
            first.Unlock();

            Assert.IsTrue(second.Lock(TimeSpan.FromSeconds(2)));

            second.Unlock();
        }

        [TestMethod]
        public void LockShouldBeReentrantOnSameInstance()
        {
            SqliteLockFile first = new SqliteLockFile(this.lockFilePath);
            SqliteLockFile other = new SqliteLockFile(this.lockFilePath);

            Assert.IsTrue(first.Lock());
            Assert.IsTrue(first.Lock());

            first.Unlock();

            Assert.IsFalse(other.Lock(TimeSpan.FromMilliseconds(300)), "Still held after one Unlock");

            first.Unlock();

            Assert.IsTrue(other.Lock(TimeSpan.FromSeconds(2)), "Released after the last Unlock");

            other.Unlock();
        }

        [TestMethod]
        public void UnlockWithoutLockShouldDoNothing()
        {
            SqliteLockFile lockFile = new SqliteLockFile(this.lockFilePath);
            SqliteLockFile other = new SqliteLockFile(this.lockFilePath);

            Assert.IsTrue(other.Lock());

            try
            {
                lockFile.Unlock();

                Assert.IsTrue(File.Exists(this.lockFilePath), "Unlock of an instance that holds nothing must not remove another lock");
            }
            finally
            {
                other.Unlock();
            }
        }

        [TestMethod]
        public async Task LockAsyncShouldWaitForReleaseThenAcquire()
        {
            SqliteLockFile first = new SqliteLockFile(this.lockFilePath);
            SqliteLockFile second = new SqliteLockFile(this.lockFilePath);

            Assert.IsTrue(first.Lock());

            Task<bool> waiting = second.LockAsync(TimeSpan.FromSeconds(5));
            await Task.Delay(500);
            Assert.IsFalse(waiting.IsCompleted, "Must wait while the lock is held");

            first.Unlock();

            Assert.IsTrue(await waiting);

            second.Unlock();
        }

        [TestMethod]
        public async Task LockAsyncShouldReturnFalseOnTimeout()
        {
            SqliteLockFile first = new SqliteLockFile(this.lockFilePath);
            SqliteLockFile second = new SqliteLockFile(this.lockFilePath);

            Assert.IsTrue(first.Lock());

            try
            {
                Assert.IsFalse(await second.LockAsync(TimeSpan.FromMilliseconds(300)));
            }
            finally
            {
                first.Unlock();
            }
        }

        [TestMethod]
        public async Task UnlockFromAnotherThreadShouldRelease()
        {
            SqliteLockFile first = new SqliteLockFile(this.lockFilePath);
            SqliteLockFile second = new SqliteLockFile(this.lockFilePath);

            Assert.IsTrue(await first.LockAsync(TimeSpan.FromSeconds(1)));

            await Task.Run(() => first.Unlock());

            Assert.IsTrue(second.Lock(TimeSpan.FromSeconds(2)));

            second.Unlock();
        }

        [TestMethod]
        public void LeftoverLockFileFromPreviousVersionShouldNotBlock()
        {
            File.WriteAllText(this.lockFilePath, "*");
            SqliteLockFile lockFile = new SqliteLockFile(this.lockFilePath);

            Assert.IsTrue(lockFile.Lock(TimeSpan.FromSeconds(1)));

            lockFile.Unlock();

            Assert.IsFalse(File.Exists(this.lockFilePath));
        }

        [TestMethod]
        public void LockInMissingDirectoryShouldFail()
        {
            string missing = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString(), "x.plock");
            SqliteLockFile lockFile = new SqliteLockFile(missing);
            Stopwatch stopwatch = Stopwatch.StartNew();

            Assert.IsFalse(lockFile.Lock(TimeSpan.FromSeconds(5)));
            Assert.IsTrue(stopwatch.Elapsed < TimeSpan.FromSeconds(2), "A missing directory must fail immediately, not after the timeout");
            Assert.IsFalse(File.Exists(missing));
        }

        [TestMethod]
        public async Task LockAsyncInMissingDirectoryShouldFailImmediately()
        {
            string missing = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString(), "x.plock");
            SqliteLockFile lockFile = new SqliteLockFile(missing);
            Stopwatch stopwatch = Stopwatch.StartNew();

            Assert.IsFalse(await lockFile.LockAsync(TimeSpan.FromSeconds(5)));
            Assert.IsTrue(stopwatch.Elapsed < TimeSpan.FromSeconds(2), "A missing directory must fail immediately, not after the timeout");

            lockFile.Unlock();
        }

        [TestMethod]
        public void FailedAttemptShouldNotRemoveTheHeldLockFile()
        {
            SqliteLockFile holder = new SqliteLockFile(this.lockFilePath);
            SqliteLockFile second = new SqliteLockFile(this.lockFilePath);
            SqliteLockFile third = new SqliteLockFile(this.lockFilePath);

            Assert.IsTrue(holder.Lock());

            try
            {
                Assert.IsFalse(second.Lock(TimeSpan.FromMilliseconds(300)));
                Assert.IsTrue(File.Exists(this.lockFilePath), "A failed attempt must not delete the lock file of the holder");
                Assert.IsFalse(third.Lock(TimeSpan.FromMilliseconds(300)), "The holder must still exclude other instances after a failed attempt");

                second.Unlock();

                Assert.IsTrue(File.Exists(this.lockFilePath), "Unlock after a failed attempt must not release the holder");
            }
            finally
            {
                holder.Unlock();
            }

            Assert.IsFalse(File.Exists(this.lockFilePath));
        }

        [TestMethod]
        public void ZeroTimeoutShouldTryOnlyOnce()
        {
            SqliteLockFile first = new SqliteLockFile(this.lockFilePath);
            SqliteLockFile second = new SqliteLockFile(this.lockFilePath);

            Assert.IsTrue(first.Lock(TimeSpan.Zero), "A free lock must be taken even with a zero timeout");

            try
            {
                Stopwatch stopwatch = Stopwatch.StartNew();

                Assert.IsFalse(second.Lock(TimeSpan.Zero));
                Assert.IsTrue(stopwatch.Elapsed < TimeSpan.FromSeconds(1));
            }
            finally
            {
                first.Unlock();
            }
        }

        [TestMethod]
        public async Task ReentrantLockShouldNotWaitAndShouldBeReleasedByTheLastUnlock()
        {
            SqliteLockFile first = new SqliteLockFile(this.lockFilePath);

            Assert.IsTrue(first.Lock());

            Stopwatch stopwatch = Stopwatch.StartNew();

            Assert.IsTrue(await first.LockAsync(TimeSpan.Zero));
            Assert.IsTrue(first.Lock(TimeSpan.Zero));
            Assert.IsTrue(stopwatch.Elapsed < TimeSpan.FromSeconds(1));

            first.Unlock();
            first.Unlock();

            Assert.IsTrue(File.Exists(this.lockFilePath), "Still held by the outer lock");

            first.Unlock();

            Assert.IsFalse(File.Exists(this.lockFilePath));
            Assert.IsTrue(first.Lock(TimeSpan.FromSeconds(1)), "The same instance must be able to lock again after a full release");

            first.Unlock();

            Assert.IsFalse(File.Exists(this.lockFilePath));
        }

        [TestMethod]
        public void UnlockTwiceShouldNotReleaseAnotherInstanceLock()
        {
            SqliteLockFile first = new SqliteLockFile(this.lockFilePath);
            SqliteLockFile second = new SqliteLockFile(this.lockFilePath);

            Assert.IsTrue(first.Lock());
            first.Unlock();

            Assert.IsTrue(second.Lock());

            first.Unlock();

            Assert.IsTrue(File.Exists(this.lockFilePath), "The lock of the second instance must stay");
            Assert.IsFalse(new SqliteLockFile(this.lockFilePath).Lock(TimeSpan.FromMilliseconds(300)));

            second.Unlock();
        }

        [TestMethod]
        public async Task LockShouldGiveMutualExclusionBetweenInstances()
        {
            string counterPath = this.lockFilePath + ".counter";
            File.WriteAllText(counterPath, "0");

            try
            {
                await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => Task.Run(async () =>
                {
                    SqliteLockFile lockFile = new SqliteLockFile(this.lockFilePath);

                    for (int index = 0; index < 5; index++)
                    {
                        Assert.IsTrue(await lockFile.LockAsync(TimeSpan.FromSeconds(60)));

                        try
                        {
                            int value = int.Parse(File.ReadAllText(counterPath));
                            await Task.Delay(5);
                            File.WriteAllText(counterPath, (value + 1).ToString());
                        }
                        finally
                        {
                            lockFile.Unlock();
                        }
                    }
                })));

                Assert.AreEqual(20, int.Parse(File.ReadAllText(counterPath)));
            }
            finally
            {
                File.Delete(counterPath);
            }
        }
    }
}
