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

        public Type ObjectType => typeof(T);

        protected virtual bool IsUpdateOnly => false;

        public Task ApplyAsync(CellarChanges changes, CellarWriteOperation operation)
        {
            if (this.IsUpdateOnly && operation.Action != CellarWriteAction.Update)
            {
                throw CellarException.NotWritable();
            }

            return operation.Action switch
            {
                CellarWriteAction.Create => this.CreateAsync(changes, operation),
                CellarWriteAction.Update => this.UpdateAsync(changes, operation),
                _ => this.DeleteAsync(changes, operation)
            };
        }

        protected abstract Task ReadAsync(CellarChanges changes, CellarFields fields, T ploudObject, bool isNew);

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

        private async Task CreateAsync(CellarChanges changes, CellarWriteOperation operation)
        {
            string identifier = operation.Identifier ?? Guid.NewGuid().ToString();

            if (!Guid.TryParseExact(identifier, "D", out _))
            {
                throw InvalidOperation(CellarWriteOperation.IdentifierField);
            }

            if (await changes.IsIdentifierUsedAsync<T>(identifier))
            {
                throw new CellarConflictException(CellarErrors.IdentifierUsed);
            }

            T ploudObject = new T { Identifier = identifier };
            await this.ReadAsync(changes, operation.Fields, ploudObject, true);
            operation.Fields.RejectOthers();
            await changes.CreateAsync(ploudObject);
            this.OnSaved(changes, ploudObject);
        }

        private async Task UpdateAsync(CellarChanges changes, CellarWriteOperation operation)
        {
            T ploudObject = await GetCurrentAsync(changes, operation);
            await this.ReadAsync(changes, operation.Fields, ploudObject, false);
            operation.Fields.RejectOthers();

            if (await changes.UpdateAsync(ploudObject))
            {
                this.OnSaved(changes, ploudObject);
            }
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
