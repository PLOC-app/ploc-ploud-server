using Microsoft.VisualStudio.TestTools.UnitTesting;
using Ploc.Ploud.Library;
using System;
using System.Data.SQLite;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Ploc.Ploud.UnitTests
{
    [TestClass]
    public class CellarLockTests
    {
        [TestCleanup]
        public void TestCleanup()
        {
            Shared.DeleteDatabase(GetType().Name);
        }

        private string LockFilePath
        {
            get
            {
                return Shared.DatabasePath(GetType().Name) + Config.SqliteLockFileExtension;
            }
        }

        private string DatabasePath
        {
            get
            {
                return Shared.DatabasePath(GetType().Name);
            }
        }

        private void ResetDatabase()
        {
            Shared.DeleteDatabase(GetType().Name);
            Shared.CopyDatabase(this.DatabasePath);
        }

        private object ExecuteScalar(string sql)
        {
            using (SQLiteConnection connection = new SQLiteConnection("DataSource=" + this.DatabasePath))
            {
                connection.Open();

                using (SQLiteCommand command = connection.CreateCommand())
                {
                    command.CommandText = sql;

                    return command.ExecuteScalar();
                }
            }
        }

        private bool TableExists(string tableName)
        {
            return Convert.ToInt64(this.ExecuteScalar("SELECT count(*) FROM sqlite_master WHERE type = 'table' AND name = '" + tableName.Replace("'", "''") + "'")) > 0;
        }

        private static Wine NewWine(ICellar cellar, string identifier)
        {
            Wine wine = cellar.CreateObject<Wine>();
            wine.Identifier = identifier;
            wine.Name = Shared.ObjectName;

            return wine;
        }

        [TestMethod]
        public async Task AcquiredLockShouldBlockAnotherCellarOnSameFile()
        {
            ICellar first = Shared.Cellar(GetType().Name);
            ICellar second = Shared.Cellar(GetType().Name);

            IDisposable scope = await first.Repository.AcquireLockAsync(TimeSpan.FromSeconds(2));
            Assert.IsNotNull(scope);

            Assert.IsNull(await second.Repository.AcquireLockAsync(TimeSpan.FromMilliseconds(300)));

            scope.Dispose();

            IDisposable secondScope = await second.Repository.AcquireLockAsync(TimeSpan.FromSeconds(2));
            Assert.IsNotNull(secondScope);

            secondScope.Dispose();
        }

        [TestMethod]
        public async Task DisposingScopeTwiceShouldNotReleaseNestedLock()
        {
            ICellar first = Shared.Cellar(GetType().Name);
            ICellar second = Shared.Cellar(GetType().Name);

            IDisposable outer = await first.Repository.AcquireLockAsync(TimeSpan.FromSeconds(2));
            IDisposable inner = await first.Repository.AcquireLockAsync(TimeSpan.FromSeconds(2));
            Assert.IsNotNull(outer);
            Assert.IsNotNull(inner);

            inner.Dispose();
            inner.Dispose();

            Assert.IsNull(await second.Repository.AcquireLockAsync(TimeSpan.FromMilliseconds(300)), "The outer lock is still held");

            outer.Dispose();

            IDisposable secondScope = await second.Repository.AcquireLockAsync(TimeSpan.FromSeconds(2));
            Assert.IsNotNull(secondScope);

            secondScope.Dispose();
        }

        [TestMethod]
        public async Task OperationsOnSameCellarShouldWorkWhileScopeIsHeld()
        {
            ICellar cellar = Shared.Cellar(GetType().Name);

            using (IDisposable scope = await cellar.Repository.AcquireLockAsync(TimeSpan.FromSeconds(2)))
            {
                Assert.IsNotNull(scope);

                Wine wine = NewWine(cellar, Shared.ObjectIdentifier);

                Assert.IsTrue(await wine.SaveAsync());
                Assert.IsNotNull(await cellar.GetAsync<Wine>(Shared.ObjectIdentifier));
                Assert.IsTrue(await wine.DeleteAsync());
            }

            Assert.IsFalse(File.Exists(this.LockFilePath));
        }

        [TestMethod]
        public async Task WriteOnAnotherCellarShouldFailWhileScopeIsHeldThenSucceed()
        {
            ICellar first = Shared.Cellar(GetType().Name);
            ICellar second = Shared.Cellar(GetType().Name);

            IDisposable scope = await first.Repository.AcquireLockAsync(TimeSpan.FromSeconds(2));
            Assert.IsNotNull(scope);

            try
            {
                Assert.IsFalse(await NewWine(second, Shared.ObjectIdentifier).SaveAsync(), "The write must not go through while another instance holds the lock");
                Assert.IsNull(first.Get<Wine>(Shared.ObjectIdentifier));
            }
            finally
            {
                scope.Dispose();
            }

            Assert.IsTrue(await NewWine(second, Shared.ObjectIdentifier).SaveAsync());
            Assert.IsNotNull(first.Get<Wine>(Shared.ObjectIdentifier));
        }

        [TestMethod]
        public async Task NoLockFileShouldRemainAfterWriteAndReadOperations()
        {
            ICellar cellar = Shared.Cellar(GetType().Name);
            Wine wine = NewWine(cellar, Shared.ObjectIdentifier);

            Assert.IsTrue(wine.Save());
            Assert.IsFalse(File.Exists(this.LockFilePath), "After Save");

            Assert.IsTrue(await wine.SaveAsync());
            Assert.IsFalse(File.Exists(this.LockFilePath), "After SaveAsync");

            Assert.IsNotNull(cellar.GetAll<Wine>());
            Assert.IsNotNull(await cellar.GetAllAsync<Wine>());
            Assert.IsFalse(File.Exists(this.LockFilePath), "After reads");

            Assert.IsTrue(wine.Delete());
            Assert.IsFalse(File.Exists(this.LockFilePath), "After Delete");

            Assert.IsTrue(await wine.DeleteAsync());
            Assert.IsFalse(File.Exists(this.LockFilePath), "After DeleteAsync");
        }

        [TestMethod]
        public async Task ConcurrentWritesFromDifferentCellarsShouldAllBeSaved()
        {
            Task<bool>[] saves = new Task<bool>[6];

            for (int index = 0; index < saves.Length; index++)
            {
                string identifier = "lock-wine-" + index;
                ICellar cellar = Shared.Cellar(GetType().Name);
                saves[index] = Task.Run(() => NewWine(cellar, identifier).SaveAsync());
            }

            bool[] results = await Task.WhenAll(saves);
            ICellar reader = Shared.Cellar(GetType().Name);

            for (int index = 0; index < saves.Length; index++)
            {
                Assert.IsTrue(results[index], "Save " + index);
                Assert.IsNotNull(reader.Get<Wine>("lock-wine-" + index), "Wine " + index);
            }

            Assert.IsFalse(File.Exists(this.LockFilePath));
        }

        [TestMethod]
        public async Task ConcurrentFirstInitializationShouldCreateASingleSecret()
        {
            this.ResetDatabase();

            Assert.IsFalse(this.TableExists("mbw"), "The test database must start without secret");

            string plainName = (string)this.ExecuteScalar("SELECT name FROM country WHERE id = '1035'");
            Assert.IsFalse(string.IsNullOrEmpty(plainName));

            const int count = 6;

            using (Barrier barrier = new Barrier(count))
            {
                Task<ICellar>[] tasks = Enumerable.Range(0, count)
                    .Select(_ => Task.Run(() =>
                    {
                        barrier.SignalAndWait();

                        return (ICellar)new Cellar(this.DatabasePath);
                    }))
                    .ToArray();

                ICellar[] cellars = await Task.WhenAll(tasks);

                Assert.AreEqual(1L, Convert.ToInt64(this.ExecuteScalar("SELECT count(*) FROM mbw")), "Exactly one secret");

                foreach (ICellar encrypting in cellars)
                {
                    string encrypted = encrypting.CryptoProvider.Encrypt("probe");

                    foreach (ICellar decrypting in cellars)
                    {
                        Assert.AreEqual("probe", decrypting.CryptoProvider.Decrypt(encrypted), "All cellars must share the same key");
                    }
                }
            }

            ICellar reader = new Cellar(this.DatabasePath);

            Assert.AreNotEqual(plainName, this.ExecuteScalar("SELECT name FROM country WHERE id = '1035'"), "The data must be encrypted");
            Assert.AreEqual(plainName, reader.Get<Country>("1035").Name, "The data must be encrypted exactly once with the stored key");
            Assert.IsFalse(File.Exists(this.LockFilePath));
        }

        [TestMethod]
        public void ConstructorShouldThrowWhenSecretIsMissingAndLockIsHeldByAnotherInstance()
        {
            Shared.Cellar(GetType().Name);
            this.ExecuteScalar("DELETE FROM mbw");

            SqliteLockFile holder = new SqliteLockFile(this.LockFilePath);
            Assert.IsTrue(holder.Lock(TimeSpan.FromSeconds(1)));

            try
            {
                Stopwatch stopwatch = Stopwatch.StartNew();

                Assert.ThrowsException<IOException>(() => new Cellar(this.DatabasePath));
                Assert.IsTrue(stopwatch.Elapsed < TimeSpan.FromSeconds(15), "The wait must be bounded");
                Assert.AreEqual(0L, Convert.ToInt64(this.ExecuteScalar("SELECT count(*) FROM mbw")), "No secret may be written without the lock");
            }
            finally
            {
                holder.Unlock();
            }

            ICellar cellar = new Cellar(this.DatabasePath);

            Assert.IsNotNull(cellar.CryptoProvider);
            Assert.AreEqual(1L, Convert.ToInt64(this.ExecuteScalar("SELECT count(*) FROM mbw")));
            Assert.IsFalse(File.Exists(this.LockFilePath));
        }

        [TestMethod]
        public async Task ConstructorAndReadsShouldNotWaitForLockWhenSecretExists()
        {
            ICellar first = Shared.Cellar(GetType().Name);
            Assert.IsTrue(await NewWine(first, Shared.ObjectIdentifier).SaveAsync());

            using (IDisposable scope = await first.Repository.AcquireLockAsync(TimeSpan.FromSeconds(2)))
            {
                Assert.IsNotNull(scope);

                Stopwatch stopwatch = Stopwatch.StartNew();

                ICellar second = new Cellar(this.DatabasePath);

                Assert.IsTrue(second.IsValid());
                Assert.AreEqual(Shared.ObjectName, (await second.GetAsync<Wine>(Shared.ObjectIdentifier)).Name);
                Assert.IsNotNull(await second.GetDashboardAsync());
                Assert.IsTrue(stopwatch.Elapsed < TimeSpan.FromSeconds(2), "Opening and reading must not wait for the write lock");
                Assert.IsTrue(File.Exists(this.LockFilePath), "The first instance still holds the lock");
            }
        }

        [TestMethod]
        public void CreateStorageShouldCreateMissingTable()
        {
            ICellar cellar = Shared.Cellar(GetType().Name);
            this.ExecuteScalar("DROP TABLE vendor");

            Assert.IsFalse(this.TableExists("vendor"));
            Assert.IsTrue(cellar.Repository.CreateStorage<Vendor>());
            Assert.IsTrue(this.TableExists("vendor"));
            Assert.IsTrue(cellar.Repository.CreateStorage<Vendor>(), "Must stay true when the table exists");
            Assert.IsFalse(File.Exists(this.LockFilePath));

            Vendor vendor = cellar.CreateObject<Vendor>();
            vendor.Identifier = Shared.ObjectIdentifier;
            vendor.Name = Shared.ObjectName;

            Assert.IsTrue(vendor.Save());
            Assert.AreEqual(Shared.ObjectName, cellar.Get<Vendor>(Shared.ObjectIdentifier).Name);
        }

        [TestMethod]
        public async Task CreateStorageOfExistingTableShouldNotWaitForLock()
        {
            ICellar first = Shared.Cellar(GetType().Name);
            ICellar second = Shared.Cellar(GetType().Name);

            using (IDisposable scope = await first.Repository.AcquireLockAsync(TimeSpan.FromSeconds(2)))
            {
                Assert.IsNotNull(scope);

                Stopwatch stopwatch = Stopwatch.StartNew();

                Assert.IsTrue(second.Repository.CreateStorage<Wine>());
                Assert.IsTrue(stopwatch.Elapsed < TimeSpan.FromSeconds(2));
            }
        }

        [TestMethod]
        public async Task CreateStorageOfMissingTableShouldWaitForLock()
        {
            ICellar first = Shared.Cellar(GetType().Name);
            ICellar second = Shared.Cellar(GetType().Name);
            this.ExecuteScalar("DROP TABLE vendor");

            IDisposable scope = await first.Repository.AcquireLockAsync(TimeSpan.FromSeconds(2));
            Assert.IsNotNull(scope);

            try
            {
                Assert.IsFalse(second.Repository.CreateStorage<Vendor>(), "The table must not be created while another instance holds the lock");
                Assert.IsFalse(this.TableExists("vendor"));
            }
            finally
            {
                scope.Dispose();
            }

            Assert.IsTrue(second.Repository.CreateStorage<Vendor>());
            Assert.IsTrue(this.TableExists("vendor"));
        }
    }
}
