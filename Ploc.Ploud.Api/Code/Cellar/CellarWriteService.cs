using Microsoft.AspNetCore.Http;
using Ploc.Ploud.Library;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Ploc.Ploud.Api
{
    public sealed class CellarWriteService : ICellarWriteService
    {
        public static readonly TimeSpan LockTimeout = TimeSpan.FromSeconds(10);

        private const double MinFreeRatio = 0.1;

        private static readonly IReadOnlyDictionary<Type, ICellarEditor> Editors = new ICellarEditor[]
        {
            new WineEditor(),
            new OrderEditor(),
            new RackEditor(),
            new RackItemEditor(),
            new OwnerEditor(),
            new VendorEditor(),
            new TastingNotesEditor(),
            new CountryEditor(),
            new RegionEditor(),
            new AppellationEditor(),
            new ColorEditor(),
            new GrapesEditor(),
            new ClassificationEditor(),
            new BottleFormatEditor(),
            new DocumentEditor()
        }.ToDictionary(editor => editor.ObjectType);

        private readonly TimeProvider timeProvider;
        private readonly DocumentLoader documentLoader;

        public CellarWriteService(TimeProvider timeProvider, DocumentLoader documentLoader)
        {
            this.timeProvider = timeProvider;
            this.documentLoader = documentLoader;
        }

        public Task<CellarChangesModel> CreateAsync(SyncSettings cellar, string type, JsonElement body, CancellationToken cancellationToken)
        {
            return this.CreateAsync(cellar, CellarResources.Get(type), body, null, cancellationToken);
        }

        public Task<CellarChangesModel> CreateDocumentAsync(SyncSettings cellar, DocumentForm form, CancellationToken cancellationToken)
        {
            return this.CreateAsync(cellar, CellarResources.Get(typeof(Document)), form.Body, form.File, cancellationToken);
        }

        public Task<CellarChangesModel> DuplicateRackAsync(SyncSettings cellar, string identifier)
        {
            return this.WriteAsync(cellar, changes => RackEditor.DuplicateAsync(changes, identifier));
        }

        public Task<CellarChangesModel> UpdateAsync(SyncSettings cellar, string type, string identifier, JsonElement body)
        {
            ICellarResource resource = CellarResources.Get(type);
            CellarFields fields = CellarFields.Parse(body);
            long? timestamp = fields.TakeTimestamp(CellarWriteOperation.TimestampField);

            return this.WriteAsync(cellar, new CellarWriteOperation(CellarWriteAction.Update, resource, identifier, timestamp, fields));
        }

        public Task<CellarChangesModel> DeleteAsync(SyncSettings cellar, string type, string identifier, IQueryCollection query)
        {
            ICellarResource resource = CellarResources.Get(type);

            return this.WriteAsync(cellar, new CellarWriteOperation(CellarWriteAction.Delete, resource, identifier, ParseTimestamp(query), null));
        }

        public async Task<CellarChangesModel> ApplyBatchAsync(SyncSettings cellar, JsonElement body, CancellationToken cancellationToken)
        {
            IReadOnlyList<CellarWriteOperation> operations = await this.LoadAllAsync(cellar, CellarWriteOperation.ParseBatch(body), cancellationToken);

            return await this.WriteAsync(cellar, async changes =>
            {
                HashSet<(ICellarResource, string)> targets = new HashSet<(ICellarResource, string)>();

                for (int i = 0; i < operations.Count; i++)
                {
                    try
                    {
                        CellarWriteOperation operation = operations[i];

                        if (operation.Identifier != null && !targets.Add((operation.Resource, operation.Identifier)))
                        {
                            throw new CellarRequestException(CellarErrors.InvalidParameter, CellarWriteOperation.IdentifierField);
                        }

                        await GetEditor(operation).ApplyAsync(changes, operation);
                    }
                    catch (CellarException exception)
                    {
                        exception.Operation = i;

                        throw;
                    }
                }
            });
        }

        public Task<CellarOptimizationModel> OptimizeAsync(SyncSettings cellar, IQueryCollection query)
        {
            CellarRequest.RejectParameters(query);

            return RunLockedAsync(cellar, async () =>
            {
                long sizeBefore = new FileInfo(cellar.PloudFilePath).Length;
                await SqliteCellarOptimizer.OptimizeAsync(cellar.PloudFilePath, MinFreeRatio);

                return new CellarOptimizationModel(new CellarSizeModel(sizeBefore, new FileInfo(cellar.PloudFilePath).Length));
            });
        }

        public Task<CellarChangesModel> CreateTemplateAsync(SyncSettings cellar, JsonElement body)
        {
            CellarFields fields = CellarFields.Parse(body);
            string name = fields.TakeText(TastingNotesTemplate.NameField);
            TastingNotesTemplate template = TastingNotesTemplate.IsName(name) || TastingNotesTemplates.IsReserved(name)
                ? TastingNotesTemplate.Parse(name, fields)
                : throw fields.Invalid(TastingNotesTemplate.NameField);

            return RunLockedAsync(cellar, async () =>
            {
                await new TastingNotesTemplates(cellar.PloudFilePath).CreateAsync(template);

                return new CellarChangesModel(new[] { new SavedObjectModel(TastingNotesTemplate.TypeName, new TastingNotesTemplateModel(template)) }, Array.Empty<DeletedObjectModel>());
            });
        }

        public Task<CellarChangesModel> DeleteTemplateAsync(SyncSettings cellar, string name, IQueryCollection query)
        {
            CellarRequest.RejectParameters(query);

            return RunLockedAsync(cellar, () =>
            {
                new TastingNotesTemplates(cellar.PloudFilePath).Delete(name);

                return Task.FromResult(new CellarChangesModel(Array.Empty<SavedObjectModel>(), new[] { new DeletedObjectModel(TastingNotesTemplate.TypeName, name) }));
            });
        }

        private async Task<CellarChangesModel> CreateAsync(SyncSettings cellar, ICellarResource resource, JsonElement body, DocumentFile file, CancellationToken cancellationToken)
        {
            CellarFields fields = CellarFields.Parse(body);
            string identifier = fields.TakeText(CellarWriteOperation.IdentifierField);

            using (DocumentQuota quota = new DocumentQuota(this.timeProvider, cancellationToken))
            {
                CellarWriteOperation operation = await this.LoadAsync(cellar, new CellarWriteOperation(CellarWriteAction.Create, resource, identifier, null, fields) { File = file }, quota);

                return await this.WriteAsync(cellar, operation);
            }
        }

        private async Task<IReadOnlyList<CellarWriteOperation>> LoadAllAsync(SyncSettings cellar, IReadOnlyList<CellarWriteOperation> operations, CancellationToken cancellationToken)
        {
            List<CellarWriteOperation> loadedOperations = new List<CellarWriteOperation>();

            using (DocumentQuota quota = new DocumentQuota(this.timeProvider, cancellationToken))
            {
                for (int i = 0; i < operations.Count; i++)
                {
                    try
                    {
                        loadedOperations.Add(await this.LoadAsync(cellar, operations[i], quota));
                    }
                    catch (CellarException exception)
                    {
                        exception.Operation = i;

                        throw;
                    }
                }
            }

            return loadedOperations;
        }

        private async Task<CellarWriteOperation> LoadAsync(SyncSettings cellar, CellarWriteOperation operation, DocumentQuota quota)
        {
            if (!DocumentLoader.IsNeeded(operation))
            {
                return operation;
            }

            EnsureEnabled(cellar);

            return await this.documentLoader.LoadAsync(operation, quota);
        }

        private Task<CellarChangesModel> WriteAsync(SyncSettings cellar, CellarWriteOperation operation)
        {
            ICellarEditor editor = GetEditor(operation);

            return this.WriteAsync(cellar, changes => editor.ApplyAsync(changes, operation));
        }

        private Task<CellarChangesModel> WriteAsync(SyncSettings cellar, Func<CellarChanges, Task> apply)
        {
            return RunLockedAsync(cellar, async () =>
            {
                using (ICellarWriter writer = await SqliteCellarWriter.BeginAsync(cellar.PloudFilePath))
                {
                    CellarChanges changes = new CellarChanges(writer, this.timeProvider.GetUtcNow(), new TastingNotesTemplates(cellar.PloudFilePath));
                    await apply(changes);
                    CellarChangesModel model = await changes.CompleteAsync();
                    await writer.CommitAsync();

                    return model;
                }
            });
        }

        private static async Task<T> RunLockedAsync<T>(SyncSettings cellar, Func<Task<T>> action)
        {
            using (IDisposable ploudLock = await PloudLocks.AcquireAsync(cellar.PloudFilePath, LockTimeout) ?? throw Locked())
            {
                EnsureEnabled(cellar);
                SqliteLockFile lockFile = new SqliteLockFile(string.Concat(cellar.PloudFilePath, Library.Config.SqliteLockFileExtension));

                if (!await lockFile.LockAsync(LockTimeout))
                {
                    throw Locked();
                }

                try
                {
                    return await action();
                }
                finally
                {
                    lockFile.Unlock();
                }
            }
        }

        private static ICellarEditor GetEditor(CellarWriteOperation operation)
        {
            ICellarEditor editor = Editors[operation.Resource.ObjectType];

            return operation.Action != CellarWriteAction.Update || editor.CanUpdate
                ? editor
                : throw new CellarException(StatusCodes.Status405MethodNotAllowed, CellarErrors.TypeNotEditable);
        }

        private static void EnsureEnabled(SyncSettings cellar)
        {
            if (!cellar.IsPloudEnabled)
            {
                throw new CellarNotFoundException(CellarErrors.CellarNotFound);
            }
        }

        private static long? ParseTimestamp(IQueryCollection query)
        {
            foreach (string name in query.Keys)
            {
                if (name != CellarWriteOperation.TimestampField)
                {
                    throw new CellarRequestException(CellarErrors.UnknownParameter, name);
                }
            }

            string value = query[CellarWriteOperation.TimestampField];

            return long.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long timestamp) ? timestamp : null;
        }

        private static CellarUnavailableException Locked()
        {
            return new CellarUnavailableException(new TimeoutException());
        }
    }
}
