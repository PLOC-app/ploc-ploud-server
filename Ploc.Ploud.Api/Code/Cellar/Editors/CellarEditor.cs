using Ploc.Ploud.Library;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Ploc.Ploud.Api
{
    public abstract class CellarEditor<T> : ICellarEditor where T : PloudObject, new()
    {
        protected const int MaxTitleLength = 255;

        protected const int MaxTextLength = 10000;

        private const string ParentColumn = "parent";

        public Type ObjectType => typeof(T);

        public Task ApplyAsync(CellarChanges changes, CellarWriteOperation operation)
        {
            return operation.Action switch
            {
                CellarWriteAction.Create => this.CreateAsync(changes, operation),
                CellarWriteAction.Update => this.UpdateAsync(changes, operation),
                _ => this.DeleteAsync(changes, operation)
            };
        }

        protected abstract Task ReadAsync(CellarChanges changes, CellarFields fields, T ploudObject, bool isNew);

        protected virtual async Task InsertAsync(CellarChanges changes, CellarFields fields, T ploudObject)
        {
            await this.ReadAsync(changes, fields, ploudObject, true);
            fields.RejectOthers();
            await changes.CreateAsync(ploudObject);
            this.OnSaved(changes, ploudObject);
        }

        protected virtual async Task SaveAsync(CellarChanges changes, CellarFields fields, T ploudObject)
        {
            await this.ReadAsync(changes, fields, ploudObject, false);
            fields.RejectOthers();

            if (await changes.UpdateAsync(ploudObject))
            {
                this.OnSaved(changes, ploudObject);
            }
        }

        protected virtual void OnSaved(CellarChanges changes, T ploudObject)
        {
        }

        protected virtual Task OnDeletingAsync(CellarChanges changes, T ploudObject)
        {
            return Task.CompletedTask;
        }

        protected static async Task<string> ReadReferenceAsync<TReference>(CellarChanges changes, CellarFields fields, string name, string currentIdentifier) where TReference : IPloudObject
        {
            if (!fields.Contains(name))
            {
                return currentIdentifier;
            }

            string identifier = null;
            fields.Text(name, MaxTitleLength, value => identifier = value);

            if (identifier == null)
            {
                return null;
            }

            IReadOnlyDictionary<string, string> names = await changes.Reader.GetNamesAsync<TReference>(new[] { identifier });

            return names.ContainsKey(identifier) ? identifier : throw fields.Invalid(name);
        }

        protected static async Task DeleteDocumentsAsync(CellarChanges changes, IEnumerable<string> parents)
        {
            foreach (Document document in await changes.Reader.GetAllAsync<Document>(ParentColumn, parents, Array.Empty<CellarOrder>()))
            {
                await changes.DeleteAsync(document);
            }
        }

        protected static async Task<T> NewAsync(CellarChanges changes, string identifier, CellarRequestException invalidIdentifier)
        {
            if (identifier == null)
            {
                return new T { Identifier = Guid.NewGuid().ToString() };
            }

            if (!Guid.TryParseExact(identifier, "D", out _))
            {
                throw invalidIdentifier;
            }

            if (await changes.IsIdentifierUsedAsync<T>(identifier))
            {
                throw new CellarConflictException(CellarErrors.IdentifierUsed);
            }

            return new T { Identifier = identifier };
        }

        private async Task CreateAsync(CellarChanges changes, CellarWriteOperation operation)
        {
            T ploudObject = await NewAsync(changes, operation.Identifier, InvalidOperation(CellarWriteOperation.IdentifierField));
            await this.InsertAsync(changes, operation.Fields, ploudObject);
        }

        private async Task UpdateAsync(CellarChanges changes, CellarWriteOperation operation)
        {
            T ploudObject = await GetCurrentAsync(changes, operation);
            await this.SaveAsync(changes, operation.Fields, ploudObject);
        }

        private async Task DeleteAsync(CellarChanges changes, CellarWriteOperation operation)
        {
            T ploudObject = await GetCurrentAsync(changes, operation);
            await this.OnDeletingAsync(changes, ploudObject);
            await changes.DeleteAsync(ploudObject);
        }

        private static async Task<T> GetCurrentAsync(CellarChanges changes, CellarWriteOperation operation)
        {
            if (string.IsNullOrEmpty(operation.Identifier))
            {
                throw InvalidOperation(CellarWriteOperation.IdentifierField);
            }

            if (operation.Timestamp == null)
            {
                throw InvalidOperation(CellarWriteOperation.TimestampField);
            }

            T ploudObject = await changes.Reader.GetAsync<T>(operation.Identifier) ?? throw new CellarNotFoundException(CellarErrors.ObjectNotFound);

            return changes.GetTimestamp(ploudObject) == operation.Timestamp ? ploudObject : throw new CellarConflictException(CellarErrors.ObjectChanged);
        }

        private static CellarRequestException InvalidOperation(string parameter)
        {
            return new CellarRequestException(CellarErrors.InvalidParameter, parameter);
        }
    }
}
