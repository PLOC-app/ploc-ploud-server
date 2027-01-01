using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Ploc.Ploud.Api;
using Ploc.Ploud.Library;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Ploc.Ploud.UnitTests
{
    [TestClass]
    public class SyncServiceTests
    {
        private const string WineIdentifier = "sync-deleted-wine";

        private SyncSettings settings;
        private SyncService service;
        private ICellar cellar;

        [TestInitialize]
        public void TestInitialize()
        {
            this.cellar = Shared.Cellar(GetType().Name);
            string path = Shared.DatabasePath(GetType().Name);
            this.settings = new SyncSettings(Path.GetDirectoryName(path), path);
            this.service = new SyncService(NullLogger<ISyncService>.Instance);
        }

        [TestCleanup]
        public void TestCleanup()
        {
            Shared.DeleteDatabase(GetType().Name);
        }

        private static SyncRequest Request(string device, SyncObjects objects)
        {
            return new SyncRequest { Device = device, LastSyncTime = 1, Objects = objects };
        }

        private static SyncObjects Wine(string name, string identifier = WineIdentifier, string device = "A")
        {
            return new SyncObjects
            {
                Wines = new PloudObjectCollection<Wine> { new Wine { Identifier = identifier, Name = name, DeviceIdentifier = device } }
            };
        }

        private static SyncObjects Deletion(string device, string identifier = WineIdentifier)
        {
            return new SyncObjects
            {
                DeletedObjects = new PloudObjectCollection<DeletedObject>
                {
                    new DeletedObject { Identifier = identifier, Type = PloudObjectType.Wine, DeviceIdentifier = device }
                }
            };
        }

        private bool HasTombstone(string identifier)
        {
            return this.cellar.GetAll<DeletedObject>().Any(deletedObject => deletedObject.Identifier == identifier && deletedObject.Type == PloudObjectType.Wine);
        }

        private string LockFilePath
        {
            get
            {
                return Shared.DatabasePath(GetType().Name) + Ploc.Ploud.Library.Config.SqliteLockFileExtension;
            }
        }

        private static object ExecuteScalar(string databasePath, string sql)
        {
            using (SQLiteConnection connection = new SQLiteConnection("DataSource=" + databasePath))
            {
                connection.Open();

                using (SQLiteCommand command = connection.CreateCommand())
                {
                    command.CommandText = sql;

                    return command.ExecuteScalar();
                }
            }
        }

        [TestMethod]
        public async Task ModificationSentAfterDeletionShouldNotRecreateObject()
        {
            await this.service.SynchronizeAsync(Request("A", Wine("created")), this.settings);
            Assert.IsNotNull(this.cellar.Get<Wine>(WineIdentifier));

            await this.service.SynchronizeAsync(Request("B", Deletion("B")), this.settings);
            Assert.IsNull(this.cellar.Get<Wine>(WineIdentifier));

            SyncResponse responseA = await this.service.SynchronizeAsync(Request("A", Wine("modified offline")), this.settings);

            Assert.IsNotNull(responseA);
            Assert.IsNull(this.cellar.Get<Wine>(WineIdentifier), "The wine must stay deleted");
            Assert.IsNotNull(responseA.Objects.DeletedObjects, "A must be told about the deletion");
            Assert.IsTrue(responseA.Objects.DeletedObjects.Any(deletedObject => deletedObject.Identifier == WineIdentifier && deletedObject.Type == PloudObjectType.Wine));
        }

        [TestMethod]
        public async Task OtherDevicesShouldNotReceiveObjectDeletedBeforeModification()
        {
            await this.service.SynchronizeAsync(Request("A", Wine("created")), this.settings);
            await this.service.SynchronizeAsync(Request("B", Deletion("B")), this.settings);
            await this.service.SynchronizeAsync(Request("A", Wine("modified offline")), this.settings);

            SyncResponse responseC = await this.service.SynchronizeAsync(Request("C", new SyncObjects()), this.settings);

            Assert.IsNotNull(responseC);
            Assert.IsTrue(responseC.Objects.Wines == null || responseC.Objects.Wines.All(wine => wine.Identifier != WineIdentifier), "C must not receive the deleted wine");
            Assert.IsNotNull(responseC.Objects.DeletedObjects);
            Assert.IsTrue(responseC.Objects.DeletedObjects.Any(deletedObject => deletedObject.Identifier == WineIdentifier));
        }

        [TestMethod]
        public async Task DeletionShouldBeKeptAfterRejectedModification()
        {
            await this.service.SynchronizeAsync(Request("B", Deletion("B")), this.settings);
            await this.service.SynchronizeAsync(Request("A", Wine("modified offline")), this.settings);
            await this.service.SynchronizeAsync(Request("A", Wine("modified again")), this.settings);

            Assert.IsTrue(this.HasTombstone(WineIdentifier));
            Assert.IsNull(this.cellar.Get<Wine>(WineIdentifier));
        }

        [TestMethod]
        public async Task ModificationSentBeforeDeletionShouldBeDeleted()
        {
            await this.service.SynchronizeAsync(Request("A", Wine("modified")), this.settings);
            await this.service.SynchronizeAsync(Request("B", Deletion("B")), this.settings);

            Assert.IsNull(this.cellar.Get<Wine>(WineIdentifier));
            Assert.IsTrue(this.HasTombstone(WineIdentifier));
        }

        [TestMethod]
        public async Task ModificationAndDeletionInSameRequestShouldDeleteObject()
        {
            SyncObjects objects = Wine("modified");
            objects.DeletedObjects = Deletion("A").DeletedObjects;

            SyncResponse response = await this.service.SynchronizeAsync(Request("A", objects), this.settings);

            Assert.IsNotNull(response);
            Assert.IsNull(this.cellar.Get<Wine>(WineIdentifier));
            Assert.IsTrue(this.HasTombstone(WineIdentifier));
        }

        [TestMethod]
        public async Task DeletionShouldNotBlockObjectOfAnotherTypeWithSameIdentifier()
        {
            await this.service.SynchronizeAsync(Request("B", Deletion("B")), this.settings);

            SyncObjects objects = new SyncObjects
            {
                Racks = new PloudObjectCollection<Rack> { new Rack { Identifier = WineIdentifier, Name = "rack", DeviceIdentifier = "A" } }
            };
            await this.service.SynchronizeAsync(Request("A", objects), this.settings);

            Assert.IsNotNull(this.cellar.Get<Rack>(WineIdentifier));
        }

        [TestMethod]
        public async Task DeletionShouldNotBlockOtherObjectsOfTheSameType()
        {
            await this.service.SynchronizeAsync(Request("B", Deletion("B", "deleted-wine")), this.settings);
            await this.service.SynchronizeAsync(Request("A", Wine("alive", "alive-wine")), this.settings);

            Assert.IsNotNull(this.cellar.Get<Wine>("alive-wine"));
            Assert.IsTrue(this.HasTombstone("deleted-wine"));
        }

        [TestMethod]
        public async Task UnrelatedObjectInSameRequestAsDeletionShouldBeSaved()
        {
            SyncObjects objects = Wine("alive", "alive-wine");
            objects.DeletedObjects = Deletion("A", "deleted-wine").DeletedObjects;

            await this.service.SynchronizeAsync(Request("A", objects), this.settings);

            Assert.IsNotNull(this.cellar.Get<Wine>("alive-wine"));
            Assert.IsTrue(this.HasTombstone("deleted-wine"));
        }

        [TestMethod]
        public async Task DeletionOnlyRequestShouldSucceed()
        {
            await this.service.SynchronizeAsync(Request("A", Wine("created")), this.settings);

            SyncResponse response = await this.service.SynchronizeAsync(Request("A", Deletion("A")), this.settings);

            Assert.IsNotNull(response);
            Assert.IsNull(this.cellar.Get<Wine>(WineIdentifier));
        }

        [TestMethod]
        public async Task SynchronizeShouldReleaseLockFile()
        {
            await this.service.SynchronizeAsync(Request("A", Wine("created")), this.settings);

            Assert.IsFalse(File.Exists(this.LockFilePath));

            ICellar other = Shared.Cellar(GetType().Name);
            IDisposable scope = await other.Repository.AcquireLockAsync(TimeSpan.FromSeconds(2));

            Assert.IsNotNull(scope, "The lock must be free after a synchronization");

            scope.Dispose();
        }

        [TestMethod]
        public async Task SynchronizeShouldWaitWhileLockIsHeldByAnotherInstanceThenSucceed()
        {
            ICellar other = Shared.Cellar(GetType().Name);
            IDisposable scope = await other.Repository.AcquireLockAsync(TimeSpan.FromSeconds(2));
            Assert.IsNotNull(scope);

            Task<SyncResponse> blocked = Task.Run(() => this.service.SynchronizeAsync(Request("A", Wine("blocked")), this.settings));

            try
            {
                Task finished = await Task.WhenAny(blocked, Task.Delay(TimeSpan.FromSeconds(7)));

                Assert.AreNotSame(blocked, finished, "The synchronization must wait while the lock is held");
            }
            finally
            {
                scope.Dispose();
            }

            Task done = await Task.WhenAny(blocked, Task.Delay(TimeSpan.FromSeconds(15)));

            Assert.AreSame(blocked, done, "The synchronization must resume once the lock is released");
            Assert.IsNotNull(await blocked);
            Assert.IsNotNull(this.cellar.Get<Wine>(WineIdentifier));
            Assert.IsFalse(File.Exists(this.LockFilePath));
        }

        [TestMethod]
        public async Task FailedSynchronizationShouldReleaseLocks()
        {
            SyncObjects invalid = new SyncObjects
            {
                DeletedObjects = new PloudObjectCollection<DeletedObject>
                {
                    new DeletedObject { Identifier = "x", Type = PloudObjectType.Unknown, DeviceIdentifier = "A" }
                }
            };

            try
            {
                await this.service.SynchronizeAsync(Request("A", invalid), this.settings);
            }
            catch (Exception)
            {
            }

            Assert.IsFalse(File.Exists(this.LockFilePath));

            Task<SyncResponse> next = Task.Run(() => this.service.SynchronizeAsync(Request("A", Wine("after failure")), this.settings));

            Assert.AreSame(next, await Task.WhenAny(next, Task.Delay(TimeSpan.FromSeconds(10))), "The semaphore and the file lock must be released");
            Assert.IsNotNull(await next);
            Assert.IsNotNull(this.cellar.Get<Wine>(WineIdentifier));
        }

        [TestMethod]
        public async Task SynchronizationWithMismatchedDocumentsShouldReturnNullAndReleaseLocks()
        {
            SyncObjects objects = new SyncObjects
            {
                Documents = new PloudObjectCollection<Document> { new Document { Identifier = "doc", Name = "doc", DeviceIdentifier = "A" } }
            };

            SyncResponse response = await this.service.SynchronizeAsync(Request("A", objects), this.settings);

            Assert.IsNull(response);
            Assert.IsFalse(File.Exists(this.LockFilePath));

            SyncResponse next = await this.service.SynchronizeAsync(Request("A", Wine("after")), this.settings);

            Assert.IsNotNull(next);
        }

        [TestMethod]
        public async Task ConcurrentModificationAndDeletionShouldAlwaysEndDeleted()
        {
            for (int index = 0; index < 10; index++)
            {
                string identifier = "race-wine-" + index;

                Task<SyncResponse> modify = Task.Run(() => this.service.SynchronizeAsync(Request("A", Wine("modified", identifier)), this.settings));
                Task<SyncResponse> delete = Task.Run(() => this.service.SynchronizeAsync(Request("B", Deletion("B", identifier)), this.settings));

                await Task.WhenAll(modify, delete);

                Assert.IsNotNull(modify.Result);
                Assert.IsNotNull(delete.Result);
                Assert.IsNull(this.cellar.Get<Wine>(identifier), "Iteration " + index);
                Assert.IsTrue(this.HasTombstone(identifier), "Iteration " + index);
            }
        }

        [TestMethod]
        public async Task ConcurrentSynchronizationsShouldAllSucceed()
        {
            Task<SyncResponse>[] tasks = Enumerable.Range(0, 8)
                .Select(index => Task.Run(() => this.service.SynchronizeAsync(Request("D" + index, Wine("wine " + index, "parallel-wine-" + index, "D" + index)), this.settings)))
                .ToArray();

            SyncResponse[] responses = await Task.WhenAll(tasks);

            Assert.IsTrue(responses.All(response => response != null));

            for (int index = 0; index < 8; index++)
            {
                Assert.IsNotNull(this.cellar.Get<Wine>("parallel-wine-" + index), "Wine " + index);
            }

            Assert.IsFalse(File.Exists(this.LockFilePath));
        }

        [TestMethod]
        public async Task SynchronizationsAndDirectWritesOnSameFileShouldAllBeSaved()
        {
            Task<SyncResponse>[] syncs = Enumerable.Range(0, 4)
                .Select(index => Task.Run(() => this.service.SynchronizeAsync(Request("S" + index, Wine("sync " + index, "mixed-sync-" + index, "S" + index)), this.settings)))
                .ToArray();

            Task<bool>[] writes = Enumerable.Range(0, 4)
                .Select(index =>
                {
                    ICellar writer = Shared.Cellar(GetType().Name);
                    Wine wine = writer.CreateObject<Wine>();
                    wine.Identifier = "mixed-write-" + index;
                    wine.Name = "write " + index;

                    return Task.Run(() => wine.SaveAsync());
                })
                .ToArray();

            SyncResponse[] syncResponses = await Task.WhenAll(syncs);
            bool[] writeResults = await Task.WhenAll(writes);

            Assert.IsTrue(syncResponses.All(response => response != null));
            Assert.IsTrue(writeResults.All(result => result));

            for (int index = 0; index < 4; index++)
            {
                Assert.IsNotNull(this.cellar.Get<Wine>("mixed-sync-" + index), "Sync " + index);
                Assert.IsNotNull(this.cellar.Get<Wine>("mixed-write-" + index), "Write " + index);
            }

            Assert.IsFalse(File.Exists(this.LockFilePath));
        }

        [TestMethod]
        public async Task DeletionShouldWinForOtherObjectTypes()
        {
            SyncObjects deletion = new SyncObjects
            {
                DeletedObjects = new PloudObjectCollection<DeletedObject>
                {
                    new DeletedObject { Identifier = "deleted-rack-item", Type = PloudObjectType.RackItem, DeviceIdentifier = "B" }
                }
            };

            SyncObjects modification = new SyncObjects
            {
                RackItems = new PloudObjectCollection<RackItem> { new RackItem { Identifier = "deleted-rack-item", Name = "modified", DeviceIdentifier = "A" } }
            };

            await this.service.SynchronizeAsync(Request("B", deletion), this.settings);
            SyncResponse response = await this.service.SynchronizeAsync(Request("A", modification), this.settings);

            Assert.IsNotNull(response);
            Assert.IsNull(this.cellar.Get<RackItem>("deleted-rack-item"));
        }

        [TestMethod]
        public async Task ReadsShouldNotWaitWhileAnotherInstanceHoldsTheLock()
        {
            await this.service.SynchronizeAsync(Request("A", Wine("created")), this.settings);

            ICellar other = Shared.Cellar(GetType().Name);

            using (IDisposable scope = await other.Repository.AcquireLockAsync(TimeSpan.FromSeconds(2)))
            {
                Assert.IsNotNull(scope);

                Stopwatch stopwatch = Stopwatch.StartNew();

                Document document = await this.service.GetDocumentAsync(new DocumentRequest { Document = "missing-document" }, this.settings);
                Dashboard dashboard = await new DashboardService().GetDashboardAsync(null, this.settings);

                Assert.IsNull(document);
                Assert.IsNotNull(dashboard);
                Assert.AreEqual(1L, dashboard.Wines);
                Assert.IsTrue(stopwatch.Elapsed < TimeSpan.FromSeconds(2), "Reads must not wait for the write lock");
            }
        }

        [TestMethod]
        public async Task PrepareForDownloadShouldReturnDecryptedCopyAndReleaseLock()
        {
            await this.service.SynchronizeAsync(Request("A", Wine("created")), this.settings);

            string copyPath = await this.service.PrepareForDownloadAsync(new DownloadRequest(), this.settings);

            try
            {
                Assert.IsNotNull(copyPath);
                Assert.AreNotEqual(Shared.DatabasePath(GetType().Name), copyPath);
                Assert.AreEqual("created", ExecuteScalar(copyPath, "SELECT name FROM wine WHERE id = '" + WineIdentifier + "'"));
                Assert.AreNotEqual("created", ExecuteScalar(Shared.DatabasePath(GetType().Name), "SELECT name FROM wine WHERE id = '" + WineIdentifier + "'"), "The source must stay encrypted");
                Assert.IsFalse(File.Exists(this.LockFilePath));
                Assert.IsFalse(File.Exists(copyPath + Ploc.Ploud.Library.Config.SqliteLockFileExtension));
            }
            finally
            {
                if (copyPath != null && File.Exists(copyPath))
                {
                    File.Delete(copyPath);
                }
            }

            Assert.IsNotNull(await this.service.SynchronizeAsync(Request("A", Wine("after download")), this.settings));
        }

        [TestMethod]
        public async Task InitializeShouldReplaceDatabaseWithASingleSecretAndReleaseLocks()
        {
            using (Stream resource = typeof(Shared).Assembly.GetManifestResourceStream("Ploc.Ploud.UnitTests.Resources.fr.ploc.co"))
            {
                InitializeRequest request = new InitializeRequest { File = new FormFile(resource, 0, resource.Length, "File", "PLOC.co") };

                Assert.IsTrue(await this.service.InitializeAsync(request, this.settings));
            }

            string path = Shared.DatabasePath(GetType().Name);

            Assert.AreEqual(1L, Convert.ToInt64(ExecuteScalar(path, "SELECT count(*) FROM mbw")));
            Assert.AreNotEqual("South Africa", ExecuteScalar(path, "SELECT name FROM country WHERE id = '1035'"));
            Assert.IsFalse(File.Exists(this.LockFilePath));

            ICellar reader = new Cellar(path);

            Assert.AreEqual("South Africa", reader.Get<Country>("1035").Name);
            Assert.IsNotNull(await this.service.SynchronizeAsync(Request("A", Wine("after initialize")), this.settings));
            Assert.AreEqual("after initialize", reader.Get<Wine>(WineIdentifier).Name);
        }

        private const string AppellationIdentifier = "12";

        private static SyncObjects AppellationObjects(string device, long timestamp = 0)
        {
            return new SyncObjects
            {
                Appellations = new PloudObjectCollection<Appellation>
                {
                    new Appellation { Identifier = AppellationIdentifier, Name = "Bordeaux", DeviceIdentifier = device, Timestamp = timestamp }
                }
            };
        }

        private static PloudObjectCollection<DeletedObject> Deletions(string device, PloudObjectType type, params long[] timestamps)
        {
            PloudObjectCollection<DeletedObject> deletedObjects = new PloudObjectCollection<DeletedObject>();
            deletedObjects.AddRange(timestamps.Select(timestamp => new DeletedObject
            {
                Identifier = AppellationIdentifier,
                Type = type,
                DeviceIdentifier = device,
                Timestamp = timestamp
            }));

            return deletedObjects;
        }

        private Task<SyncResponse> SynchronizeAsync(string device, SyncObjects objects, long lastSyncTime = 1)
        {
            return this.service.SynchronizeAsync(new SyncRequest { Device = device, LastSyncTime = lastSyncTime, Objects = objects }, this.settings);
        }

        private int CountDeletions(PloudObjectType type)
        {
            return this.cellar.GetAll<DeletedObject>().Count(deletedObject => deletedObject.Identifier == AppellationIdentifier && deletedObject.Type == type);
        }

        private Task DeleteAppellationAsync(string device)
        {
            return this.SynchronizeAsync(device, new SyncObjects { DeletedObjects = Deletions(device, PloudObjectType.Appellation, 1) });
        }

        [TestMethod]
        public async Task ObjectRecreatedByDeletingDeviceShouldBeSavedAndSentToOtherDevices()
        {
            await this.SynchronizeAsync("A", AppellationObjects("A"));
            await this.DeleteAppellationAsync("A");
            Assert.IsNull(this.cellar.Get<Appellation>(AppellationIdentifier));

            SyncResponse responseA = await this.SynchronizeAsync("A", AppellationObjects("A"));
            SyncResponse responseC = await this.SynchronizeAsync("C", new SyncObjects());

            Assert.AreEqual("Bordeaux", this.cellar.Get<Appellation>(AppellationIdentifier).Name);
            Assert.AreEqual(0, this.CountDeletions(PloudObjectType.Appellation));
            Assert.IsNull(responseA.Objects.DeletedObjects);
            Assert.IsNull(responseC.Objects.DeletedObjects);
            Assert.IsTrue(responseC.Objects.Appellations.Any(appellation => appellation.Identifier == AppellationIdentifier));
        }

        [TestMethod]
        [DataRow(1, true)]
        [DataRow(0, false)]
        [DataRow(-1, false)]
        public async Task ObjectSentByAnotherDeviceShouldBeSavedOnlyIfDeletionWasAlreadyReceived(int offset, bool isSaved)
        {
            await this.DeleteAppellationAsync("A");
            long deletionTime = this.cellar.GetAll<DeletedObject>().Single(deletedObject => deletedObject.Identifier == AppellationIdentifier).Timestamp;

            SyncResponse response = await this.SynchronizeAsync("B", AppellationObjects("B"), deletionTime + offset);

            Assert.AreEqual(isSaved, this.cellar.Get<Appellation>(AppellationIdentifier) != null);
            Assert.AreEqual(isSaved ? 0 : 1, this.CountDeletions(PloudObjectType.Appellation));
            Assert.AreEqual(!isSaved, response.Objects.DeletedObjects != null && response.Objects.DeletedObjects.Any(deletedObject => deletedObject.Identifier == AppellationIdentifier));
        }

        [TestMethod]
        [DataRow(300L, true)]
        [DataRow(200L, false)]
        [DataRow(150L, false)]
        public async Task LatestChangeShouldWinWhenDeletionAndObjectAreInSameRequest(long objectTimestamp, bool isSaved)
        {
            await this.SynchronizeAsync("A", AppellationObjects("A"));

            SyncObjects objects = AppellationObjects("A", objectTimestamp);
            objects.DeletedObjects = Deletions("A", PloudObjectType.Appellation, 200, 100);
            await this.SynchronizeAsync("A", objects);

            Assert.AreEqual(isSaved, this.cellar.Get<Appellation>(AppellationIdentifier) != null);
            Assert.AreEqual(isSaved, this.CountDeletions(PloudObjectType.Appellation) == 0);
        }

        [TestMethod]
        public async Task ObjectRecreatedInSameRequestShouldReplaceDeletionOfAnotherDevice()
        {
            await this.DeleteAppellationAsync("B");

            SyncObjects objects = AppellationObjects("A", 300);
            objects.DeletedObjects = Deletions("A", PloudObjectType.Appellation, 200);
            SyncResponse response = await this.SynchronizeAsync("A", objects);

            Assert.IsNotNull(this.cellar.Get<Appellation>(AppellationIdentifier));
            Assert.AreEqual(0, this.CountDeletions(PloudObjectType.Appellation));
            Assert.IsNull(response.Objects.DeletedObjects);
        }

        [TestMethod]
        public async Task RecreatedObjectShouldKeepDeletionOfAnotherTypeWithSameIdentifier()
        {
            await this.DeleteAppellationAsync("A");
            await this.SynchronizeAsync("A", new SyncObjects { DeletedObjects = Deletions("A", PloudObjectType.Region, 1) });

            await this.SynchronizeAsync("A", AppellationObjects("A"));

            Assert.AreEqual(0, this.CountDeletions(PloudObjectType.Appellation));
            Assert.AreEqual(1, this.CountDeletions(PloudObjectType.Region));
        }

        [TestMethod]
        public async Task RecreatedObjectShouldRemoveDuplicateDeletions()
        {
            await this.DeleteAppellationAsync("A");
            ExecuteScalar(Shared.DatabasePath(GetType().Name), "INSERT INTO ploud SELECT * FROM ploud WHERE id = '" + AppellationIdentifier + "'");
            Assert.AreEqual(2, this.CountDeletions(PloudObjectType.Appellation));

            await this.SynchronizeAsync("A", AppellationObjects("A"));

            Assert.IsNotNull(this.cellar.Get<Appellation>(AppellationIdentifier));
            Assert.AreEqual(0, this.CountDeletions(PloudObjectType.Appellation));
        }

        [TestMethod]
        public async Task RecreatedObjectShouldBeDeletableAgain()
        {
            await this.DeleteAppellationAsync("A");
            await this.SynchronizeAsync("A", AppellationObjects("A"));
            await this.DeleteAppellationAsync("A");
            await this.SynchronizeAsync("B", AppellationObjects("B"));

            Assert.IsNull(this.cellar.Get<Appellation>(AppellationIdentifier));
            Assert.AreEqual(1, this.CountDeletions(PloudObjectType.Appellation));
        }

        [TestMethod]
        public async Task WineRecreatedByDeletingDeviceShouldBeSaved()
        {
            await this.SynchronizeAsync("A", Wine("created"));
            await this.SynchronizeAsync("A", Deletion("A"));
            await this.SynchronizeAsync("A", Wine("recreated"));

            Assert.AreEqual("recreated", this.cellar.Get<Wine>(WineIdentifier).Name);
            Assert.IsFalse(this.HasTombstone(WineIdentifier));
        }

        public static IEnumerable<object[]> SyncedTypes
        {
            get
            {
                return Enum.GetValues<PloudObjectType>().Where(type => type != PloudObjectType.Unknown).Select(type => new object[] { type });
            }
        }

        private static SyncRequest RequestWithObject(string device, PloudObjectType type)
        {
            Type ploudObjectType = type.GetAttribute<MappingToAttribute>().Type;
            PloudObject ploudObject = (PloudObject)Activator.CreateInstance(ploudObjectType);
            ploudObject.Identifier = AppellationIdentifier;
            ploudObject.Name = "object.jpg";
            ploudObject.DeviceIdentifier = device;

            Type collectionType = typeof(PloudObjectCollection<>).MakeGenericType(ploudObjectType);
            IList collection = (IList)Activator.CreateInstance(collectionType);
            collection.Add(ploudObject);

            SyncObjects objects = new SyncObjects();
            typeof(SyncObjects).GetProperties().Single(property => property.PropertyType == collectionType).SetValue(objects, collection);
            SyncRequest request = Request(device, objects);

            if (type == PloudObjectType.Document)
            {
                request.Files = new FormFileCollection { new FormFile(new MemoryStream(new byte[] { 1, 2, 3 }), 0, 3, "File", "object.jpg") };
            }

            return request;
        }

        [TestMethod]
        [DynamicData(nameof(SyncedTypes))]
        public async Task DeletedObjectShouldOnlyBeRecreatedByDeviceThatKnowsTheDeletion(PloudObjectType type)
        {
            Type ploudObjectType = type.GetAttribute<MappingToAttribute>().Type;

            await this.service.SynchronizeAsync(RequestWithObject("A", type), this.settings);
            Assert.IsNotNull(this.cellar.Get(AppellationIdentifier, ploudObjectType));

            await this.SynchronizeAsync("A", new SyncObjects { DeletedObjects = Deletions("A", type, 1) });
            Assert.IsNull(this.cellar.Get(AppellationIdentifier, ploudObjectType));

            await this.service.SynchronizeAsync(RequestWithObject("B", type), this.settings);
            Assert.IsNull(this.cellar.Get(AppellationIdentifier, ploudObjectType));
            Assert.AreEqual(1, this.CountDeletions(type));

            await this.service.SynchronizeAsync(RequestWithObject("A", type), this.settings);
            Assert.IsNotNull(this.cellar.Get(AppellationIdentifier, ploudObjectType));
            Assert.AreEqual(0, this.CountDeletions(type));
        }

        [TestMethod]
        public async Task ObjectShouldBeRejectedWhenOneOfItsDeletionsIsSentInResponse()
        {
            await this.DeleteAppellationAsync("A");
            await this.DeleteAppellationAsync("B");
            int numberOfDeletions = this.CountDeletions(PloudObjectType.Appellation);
            ExecuteScalar(Shared.DatabasePath(GetType().Name), "INSERT INTO ploud (id, sid, type, tp) SELECT id, 'C', type, tp FROM ploud WHERE id = '" + AppellationIdentifier + "' LIMIT 1");

            SyncResponse response = await this.SynchronizeAsync("C", AppellationObjects("C"));

            Assert.IsNull(this.cellar.Get<Appellation>(AppellationIdentifier));
            Assert.AreEqual(numberOfDeletions + 1, this.CountDeletions(PloudObjectType.Appellation));
            Assert.IsTrue(response.Objects.DeletedObjects.Any(deletedObject => deletedObject.Identifier == AppellationIdentifier));
        }
    }
}
