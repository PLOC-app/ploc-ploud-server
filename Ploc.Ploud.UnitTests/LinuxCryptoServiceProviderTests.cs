using Microsoft.VisualStudio.TestTools.UnitTesting;
using Ploc.Ploud.Library;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Ploc.Ploud.UnitTests
{
    [TestClass]
    public class LinuxCryptoServiceProviderTests
    {
        private const int KeySize = 2048;

        private string directory;
        private string keyFilePath;

        [TestInitialize]
        public void Initialize()
        {
            this.directory = Path.Combine(Path.GetTempPath(), "PLOUD.keys." + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(this.directory);
            this.keyFilePath = Path.Combine(this.directory, "ploud.bin");
        }

        [TestCleanup]
        public void Cleanup()
        {
            Directory.Delete(this.directory, true);
        }

        [TestMethod]
        public void LoadingAnExistingKeyShouldNotWriteTheFile()
        {
            string key = this.LoadKey();
            DateTime lastWrite = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            File.SetLastWriteTimeUtc(this.keyFilePath, lastWrite);

            Assert.AreEqual(key, this.LoadKey());
            Assert.AreEqual(lastWrite, File.GetLastWriteTimeUtc(this.keyFilePath));
        }

        [TestMethod]
        public void ConcurrentCreationsShouldShareASingleKey()
        {
            for (int iteration = 0; iteration < 5; iteration++)
            {
                File.Delete(this.keyFilePath);

                string[] keys = RunConcurrently(8, index => this.LoadKey());

                Assert.AreEqual(1, keys.Distinct().Count(), "Iteration " + iteration);
                Assert.AreEqual(keys[0], this.LoadKey(), "Iteration " + iteration);
                Assert.AreEqual(1, Directory.GetFiles(this.directory).Length, "Iteration " + iteration);
            }
        }

        [TestMethod]
        public void ConcurrentLoadsShouldAllSucceed()
        {
            string key = this.LoadKey();

            string[] keys = RunConcurrently(8, index =>
            {
                string loaded = null;

                for (int iteration = 0; iteration < 200; iteration++)
                {
                    loaded = this.LoadKey();
                }

                return loaded;
            });

            Assert.IsTrue(keys.All(loaded => loaded == key));
        }

        [TestMethod]
        public void LoadsDuringImportsShouldReadACompleteKey()
        {
            if (OperatingSystem.IsWindows())
            {
                Assert.Inconclusive("Windows does not replace a file opened by another reader.");
            }

            string firstKey = this.LoadKey();
            string secondKey;

            using (LinuxCryptoServiceProvider other = new LinuxCryptoServiceProvider(KeySize, Path.Combine(this.directory, "other.bin")))
            {
                secondKey = other.Export();
            }

            HashSet<string> expected = new HashSet<string> { firstKey, secondKey };

            RunConcurrently(8, index =>
            {
                for (int iteration = 0; iteration < 100; iteration++)
                {
                    using (LinuxCryptoServiceProvider provider = new LinuxCryptoServiceProvider(KeySize, this.keyFilePath))
                    {
                        Assert.IsTrue(expected.Contains(provider.Export()));

                        if (index < 2)
                        {
                            provider.Import(index == 0 ? firstKey : secondKey);
                        }
                    }
                }

                return true;
            });

            Assert.AreEqual(2, Directory.GetFiles(this.directory).Length);
        }

        [TestMethod]
        public void InvalidImportShouldKeepTheExistingKey()
        {
            string key = this.LoadKey();

            using (LinuxCryptoServiceProvider provider = new LinuxCryptoServiceProvider(KeySize, this.keyFilePath))
            {
                Assert.ThrowsException<System.Security.Cryptography.CryptographicException>(() => provider.Import("invalid"));
            }

            Assert.AreEqual(key, this.LoadKey());
        }

        [TestMethod]
        public void CreationInAReadOnlyDirectoryShouldReportTheAccessError()
        {
            if (OperatingSystem.IsWindows() || Environment.UserName == "root")
            {
                Assert.Inconclusive("Directory permissions do not apply here.");
                return;
            }

            UnixFileMode mode = File.GetUnixFileMode(this.directory);
            File.SetUnixFileMode(this.directory, UnixFileMode.UserRead | UnixFileMode.UserExecute);

            try
            {
                Assert.ThrowsException<UnauthorizedAccessException>(() => this.LoadKey());
            }
            finally
            {
                File.SetUnixFileMode(this.directory, mode);
            }
        }

        private string LoadKey()
        {
            using (LinuxCryptoServiceProvider provider = new LinuxCryptoServiceProvider(KeySize, this.keyFilePath))
            {
                return provider.Export();
            }
        }

        private static T[] RunConcurrently<T>(int count, Func<int, T> action)
        {
            using (Barrier barrier = new Barrier(count))
            {
                Task<T>[] tasks = Enumerable.Range(0, count)
                    .Select(index => Task.Factory.StartNew(() =>
                    {
                        barrier.SignalAndWait();

                        return action(index);
                    }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default))
                    .ToArray();

                Task.WaitAll(tasks);

                return tasks.Select(task => task.Result).ToArray();
            }
        }
    }
}
