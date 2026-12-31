using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Ploc.Ploud.Library;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Ploc.Ploud.Api
{
    public sealed class SyncService : ISyncService
    {
        private readonly ILogger<ISyncService> logger;

        public SyncService(ILogger<ISyncService> logger)
        {
            this.logger = logger;
        }

        private static readonly TimeSpan SyncLockTimeout = TimeSpan.FromSeconds(60);

        private static async Task<T> RunLockedAsync<T>(string ploudFilePath, Func<Task<T>> action)
        {
            using (IDisposable ploudLock = await PloudLocks.AcquireAsync(ploudFilePath, SyncLockTimeout))
            {
                return ploudLock == null ? default(T) : await action();
            }
        }

        public Task<SyncResponse> SynchronizeAsync(SyncRequest syncRequest, SyncSettings syncSettings)
        {
            return RunLockedAsync(syncSettings.PloudFilePath, () => this.SynchronizeCoreAsync(syncRequest, syncSettings));
        }

        public Task<string> PrepareForDownloadAsync(DownloadRequest request, SyncSettings syncSettings)
        {
            return RunLockedAsync(syncSettings.PloudFilePath, () => this.PrepareForDownloadCoreAsync(request, syncSettings));
        }

        public Task<bool> InitializeAsync(InitializeRequest request, SyncSettings syncSettings)
        {
            return RunLockedAsync(syncSettings.PloudFilePath, () => this.InitializeCoreAsync(request, syncSettings));
        }

        public Task<bool> EraseDataAsync(EraseDataRequest request, SyncSettings syncSettings)
        {
            return RunLockedAsync(syncSettings.PloudFilePath, () => this.EraseDataCoreAsync(request, syncSettings));
        }

        private async Task<SyncResponse> SynchronizeCoreAsync(SyncRequest syncRequest, SyncSettings syncSettings)
        {
            ICellar cellar = new Cellar(syncSettings.PloudFilePath);

            if (!cellar.IsValid())
            {
                return null;
            }

            using (IDisposable ploudLock = await cellar.Repository.AcquireLockAsync(SyncLockTimeout))
            {
                if (ploudLock == null)
                {
                    this.logger.LogError("SyncService.SynchronizeAsync({Token}), ploud is locked by another process", syncRequest.Token);

                    return null;
                }

                return await this.ApplyAndCollectAsync(cellar, syncRequest, syncSettings);
            }
        }

        private async Task<SyncResponse> ApplyAndCollectAsync(ICellar cellar, SyncRequest syncRequest, SyncSettings syncSettings)
        {
            SyncObjects syncObjects = syncRequest.Objects;

            int numberOfDocuments = syncRequest.Objects.GetCount(syncObjects.Documents);
            int numberOfFiles = syncRequest.Files == null ? 0 : syncRequest.Files.Count;

            if (numberOfDocuments != numberOfFiles)
            {
                this.logger.LogError("SyncService.SynchronizeAsync({Token}), {NumberOfDocuments} != {NumberOfFiles}", syncRequest.Token, numberOfDocuments, numberOfFiles);

                return null;
            }

            if (numberOfFiles > 0)
            {
                for (int position = 0; position < numberOfFiles; position++)
                {
                    Document inputDocument = syncObjects.Documents[position];
                    IFormFile inputFile = syncRequest.Files[position];

                    using (MemoryStream memoryStream = new MemoryStream())
                    {
                        inputFile.CopyTo(memoryStream);
                        inputDocument.Data = memoryStream.ToArray();
                    }
                }
            }

            HashSet<(Type Type, string Identifier)> recreatedKeys = RemoveOutdatedDeletions(syncObjects);
            PloudObjectCollection<DeletedObject> deletedObjects = syncObjects.AllDeletedObjects(cellar);
            
            if (deletedObjects != null && deletedObjects.Count > 0)
            {
                PloudObjectCollection<IPloudObject> ploudObjectsToDelete = new PloudObjectCollection<IPloudObject>();

                foreach (DeletedObject deletedObject in deletedObjects)
                {
                    IPloudObject ploudObjectToDelete = deletedObject.PloudObject;

                    if (ploudObjectToDelete == null)
                    {
                        continue;
                    }
                    ploudObjectsToDelete.Add(ploudObjectToDelete);
                }

                await cellar.DeleteAsync(ploudObjectsToDelete);
            }

            PloudObjectCollection<IPloudObject> ploudObjectsToUpdate = syncObjects.AllObjects(cellar);

            if (ploudObjectsToUpdate != null && ploudObjectsToUpdate.Count > 0)
            {
                await this.SaveObjectsAsync(cellar, syncRequest, ploudObjectsToUpdate, recreatedKeys);
            }

            SyncObjectsOptions syncObjectsOptions = new SyncObjectsOptions(syncRequest.LastSyncTime, syncRequest.Device);
            SyncResponse syncResponse = new SyncResponse();
            syncResponse.Objects = await cellar.GetSyncObjectsAsync(syncObjectsOptions);

            syncResponse.Objects.Documents.MapUrl(syncSettings.DownloadFileUrlFormat);

            return syncResponse;
        }

        private static HashSet<(Type Type, string Identifier)> RemoveOutdatedDeletions(SyncObjects syncObjects)
        {
            HashSet<(Type Type, string Identifier)> recreatedKeys = new HashSet<(Type, string)>();

            if (syncObjects.DeletedObjects == null || syncObjects.DeletedObjects.Count == 0)
            {
                return recreatedKeys;
            }

            Dictionary<(Type Type, string Identifier), long> deletionTimes = new Dictionary<(Type, string), long>();

            foreach (DeletedObject deletedObject in syncObjects.DeletedObjects)
            {
                if (!TryGetDeletedKey(deletedObject, out (Type Type, string Identifier) key))
                {
                    continue;
                }

                if (!deletionTimes.TryGetValue(key, out long deletionTime) || deletedObject.Timestamp > deletionTime)
                {
                    deletionTimes[key] = deletedObject.Timestamp;
                }
            }

            foreach (IPloudObject ploudObject in syncObjects.GetReceivedObjects())
            {
                (Type Type, string Identifier) key = (ploudObject.GetType(), ploudObject.Identifier);

                if (deletionTimes.TryGetValue(key, out long deletionTime) && ploudObject.Timestamp > deletionTime)
                {
                    recreatedKeys.Add(key);
                }
            }

            syncObjects.DeletedObjects.RemoveAll(deletedObject => TryGetDeletedKey(deletedObject, out (Type Type, string Identifier) key) && recreatedKeys.Contains(key));

            return recreatedKeys;
        }

        private async Task SaveObjectsAsync(ICellar cellar, SyncRequest syncRequest, PloudObjectCollection<IPloudObject> ploudObjects, HashSet<(Type Type, string Identifier)> recreatedKeys)
        {
            HashSet<(Type Type, string Identifier)> rejectedKeys = new HashSet<(Type, string)>();
            Dictionary<(Type Type, string Identifier), DeletedObject> knownDeletions = new Dictionary<(Type, string), DeletedObject>();

            if (ploudObjects.Any(ploudObject => !(ploudObject is DeletedObject)))
            {
                foreach (DeletedObject deletedObject in await cellar.GetAllAsync<DeletedObject>() ?? new PloudObjectCollection<DeletedObject>())
                {
                    if (!TryGetDeletedKey(deletedObject, out (Type Type, string Identifier) key))
                    {
                        continue;
                    }

                    knownDeletions[key] = deletedObject;

                    if (IsSentInResponse(deletedObject, syncRequest) && !recreatedKeys.Contains(key))
                    {
                        rejectedKeys.Add(key);
                    }
                }

                foreach (DeletedObject deletedObject in ploudObjects.OfType<DeletedObject>())
                {
                    if (TryGetDeletedKey(deletedObject, out (Type Type, string Identifier) key))
                    {
                        rejectedKeys.Add(key);
                    }
                }
            }

            PloudObjectCollection<IPloudObject> objectsToSave = new PloudObjectCollection<IPloudObject>();
            PloudObjectCollection<DeletedObject> deletionsToRemove = new PloudObjectCollection<DeletedObject>();

            foreach (IPloudObject ploudObject in ploudObjects)
            {
                if (!(ploudObject is DeletedObject))
                {
                    (Type Type, string Identifier) key = (ploudObject.GetType(), ploudObject.Identifier);

                    if (rejectedKeys.Contains(key))
                    {
                        this.logger.LogInformation("SyncService: ignoring update of deleted object {Identifier}", ploudObject.Identifier);
                        continue;
                    }

                    if (knownDeletions.TryGetValue(key, out DeletedObject knownDeletion))
                    {
                        this.logger.LogInformation("SyncService: recreating deleted object {Type} {Identifier}", key.Type.Name, key.Identifier);
                        deletionsToRemove.Add(knownDeletion);
                    }
                }

                objectsToSave.Add(ploudObject);
            }

            if (objectsToSave.Count == 0)
            {
                return;
            }

            bool isSaved = await cellar.SaveAsync(objectsToSave);

            if (isSaved && deletionsToRemove.Count > 0)
            {
                await cellar.DeleteAsync(deletionsToRemove);
            }
        }

        private static bool IsSentInResponse(DeletedObject deletedObject, SyncRequest syncRequest)
        {
            return deletedObject.Timestamp >= syncRequest.LastSyncTime
                && deletedObject.DeviceIdentifier != null
                && deletedObject.DeviceIdentifier != syncRequest.Device;
        }

        private static bool TryGetDeletedKey(DeletedObject deletedObject, out (Type Type, string Identifier) key)
        {
            Type ploudObjectType = Enum.IsDefined(typeof(PloudObjectType), deletedObject.Type)
                ? deletedObject.Type.GetAttribute<MappingToAttribute>()?.Type
                : null;

            key = (ploudObjectType, deletedObject.Identifier);

            return ploudObjectType != null;
        }

        public async Task<Document> GetDocumentAsync(DocumentRequest documentRequest, SyncSettings syncSettings)
        {
            ICellar cellar = new Cellar(syncSettings.PloudFilePath);
            
            if (!cellar.IsValid())
            {
                return null;
            }

            return await cellar.GetAsync<Document>(documentRequest.Document);
        }

        private async Task<string> PrepareForDownloadCoreAsync(DownloadRequest request, SyncSettings syncSettings)
        {
            if (string.IsNullOrEmpty(syncSettings.PloudFilePath) || !File.Exists(syncSettings.PloudFilePath))
            {
                return null;
            }

            string randomFileName = string.Concat(Guid.NewGuid(), ".config");
            string cellarFilePath = Path.Combine(syncSettings.PloudDirectory, randomFileName);

            ICellar sourceCellar = new Cellar(syncSettings.PloudFilePath);
            await sourceCellar.CopyToAsync(cellarFilePath);

            ICellar targetCellar = new Cellar(cellarFilePath);
            await targetCellar.ExecuteAsync(CellarOperation.Decrypt);

            bool isValid = targetCellar.IsValid();
            
            return isValid ? cellarFilePath : null;
        }

        private async Task<bool> InitializeCoreAsync(InitializeRequest request, SyncSettings syncSettings)
        {
            if (request.File == null)
            {
                return false;
            }

            if (!Directory.Exists(syncSettings.PloudDirectory))
            {
                Directory.CreateDirectory(syncSettings.PloudDirectory);
            }

            this.Delete(syncSettings.PloudFilePath);

            bool success = false;

            using (Stream outputStream = new FileStream(syncSettings.PloudFilePath, FileMode.Create))
            {
                try
                {
                    await request.File.CopyToAsync(outputStream);
                    success = true;
                }
                catch (Exception ex)
                {
                    Logger.Error(ex);
                }
            }

            if (!success)
            {
                File.Delete(syncSettings.PloudFilePath);
            
                return false;
            }
            
            ICellar cellar = new Cellar(syncSettings.PloudFilePath);
            success = cellar.IsValid();
            
            if (success)
            {
                success = await cellar.ExecuteAsync(CellarOperation.ClearTimestamp);
            }
            
            if (!success)
            {
                File.Delete(syncSettings.PloudFilePath);
            }

            return success;
        }

        public async Task<bool> UninitializeAsync(UninitializeRequest request, SyncSettings syncSettings)
        {
            return await Task.FromResult(true);
        }

        private async Task<bool> EraseDataCoreAsync(EraseDataRequest request, SyncSettings syncSettings)
        {
            await Task.Run(() =>
            {
                this.Delete(syncSettings.PloudDirectory);
                this.Delete(syncSettings.PloudFilePath);
            });

            return true;
        }

        private void Delete(string fileOrDirectory)
        {
            if (!Directory.Exists(fileOrDirectory) && !File.Exists(fileOrDirectory))
            {
                return;
            }

            FileAttributes fileAttributes = File.GetAttributes(fileOrDirectory);

            if (fileAttributes.HasFlag(FileAttributes.Directory))
            {
                foreach (string filePath in Directory.GetFiles(fileOrDirectory))
                {
                    File.Delete(filePath);
                }

                Directory.Delete(fileOrDirectory);
            }
            else
            {
                if (File.Exists(fileOrDirectory))
                {
                    File.Delete(fileOrDirectory);
                }
            }
        }
    }
}
