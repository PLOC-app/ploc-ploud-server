using Ploc.Ploud.Library;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Ploc.Ploud.Api
{
    public abstract class CellarEditor<T> : ICellarEditor where T : PloudObject, new()
    {
        protected const int MaxTitleLength = 255;

        protected const int MaxTextLength = 10000;

        public const double MaxLatitude = 90;

        public const double MaxLongitude = 180;

        protected const string ParentColumn = "parent";

        private const string NameField = "name";

        private const string ImageColumn = "image";

        private const string CoverImageColumn = "coverimage";

        private static readonly IReadOnlyList<CellarOrder> DocumentOrders = new[] { new CellarOrder("ordr", false) };

        public Type ObjectType => typeof(T);

        public virtual bool CanUpdate => true;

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

        protected virtual void OnCreating(CellarWriteOperation operation, T ploudObject)
        {
        }

        protected virtual void OnSaved(CellarChanges changes, T ploudObject)
        {
        }

        protected virtual Task OnDeletingAsync(CellarChanges changes, T ploudObject)
        {
            return Task.CompletedTask;
        }

        protected virtual Task OnDeletedAsync(CellarChanges changes, T ploudObject)
        {
            return Task.CompletedTask;
        }

        protected static void ReadName(CellarFields fields, T ploudObject, bool isNew)
        {
            fields.RequiredText(NameField, MaxTitleLength, value => ploudObject.Name = value);

            if (isNew && ploudObject.Name == null)
            {
                throw fields.Invalid(NameField);
            }
        }

        protected static async Task<string> ReadParentAsync<TParent>(CellarChanges changes, CellarFields fields, string name, string currentIdentifier, bool isNew) where TParent : IPloudObject
        {
            bool isRequired = isNew || fields.Contains(name);
            string identifier = await ReadReferenceAsync<TParent>(changes, fields, name, currentIdentifier);

            return identifier != null || !isRequired ? identifier : throw fields.Invalid(name);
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

        protected static void ReadLocation(CellarFields fields, Action<double, double> set)
        {
            fields.Object("location", () => set(0, 0), location =>
            {
                double latitude = 0;
                double longitude = 0;
                location.RequiredNumber("latitude", -MaxLatitude, MaxLatitude, value => latitude = value);
                location.RequiredNumber("longitude", -MaxLongitude, MaxLongitude, value => longitude = value);
                set(latitude, longitude);
            });
        }

        protected static async Task UpdateLinkedAsync<TLinked>(CellarChanges changes, string column, IEnumerable<string> identifiers, Action<TLinked> update) where TLinked : IPloudObject, new()
        {
            foreach (TLinked linkedObject in await changes.Reader.GetAllAsync<TLinked>(column, identifiers, Array.Empty<CellarOrder>()))
            {
                update(linkedObject);
                await changes.UpdateAsync(linkedObject);
            }
        }

        protected static async Task DeleteDocumentsAsync<TParent>(CellarChanges changes, IEnumerable<string> parents) where TParent : IPloudObject
        {
            PloudObjectType expectedType = CellarChanges.GetObjectType<TParent>();
            IReadOnlyList<string> identifiers = await DeleteChildDocumentsAsync(changes, expectedType, parents);

            while (identifiers.Count > 0)
            {
                await UnlinkDocumentsAsync(changes, identifiers);
                identifiers = await DeleteChildDocumentsAsync(changes, PloudObjectType.Document, identifiers);
            }
        }

        protected static async Task UnlinkDocumentsAsync(CellarChanges changes, IReadOnlyList<string> documents)
        {
            IReadOnlyList<Wine> imageWines = await changes.Reader.GetAllAsync<Wine>(ImageColumn, documents, Array.Empty<CellarOrder>());
            IReadOnlyList<Wine> coverImageWines = await changes.Reader.GetAllAsync<Wine>(CoverImageColumn, documents, Array.Empty<CellarOrder>());

            foreach (Wine wine in imageWines.Concat(coverImageWines).DistinctBy(wine => wine.Identifier))
            {
                if (documents.Contains(wine.Image))
                {
                    SetImage(wine, null);
                }

                if (documents.Contains(wine.CoverImage))
                {
                    SetCoverImage(wine, null);
                }

                if (string.IsNullOrEmpty(wine.Image) && string.IsNullOrEmpty(wine.CoverImage))
                {
                    SetImage(wine, await GetFirstImageAsync(changes, wine));
                }

                await changes.UpdateAsync(wine);
            }

            foreach (TastingNotes tastingNotes in await changes.Reader.GetAllAsync<TastingNotes>(ImageColumn, documents, Array.Empty<CellarOrder>()))
            {
                SetImage(tastingNotes, await GetFirstImageAsync(changes, tastingNotes));
                await changes.UpdateAsync(tastingNotes);
            }
        }

        protected static void SetImage(Wine wine, Document document)
        {
            (wine.Image, wine.ImageWidth, wine.ImageHeight) = (document?.Identifier, document?.Width ?? 0, document?.Height ?? 0);
        }

        protected static void SetCoverImage(Wine wine, Document document)
        {
            (wine.CoverImage, wine.CoverImageWidth, wine.CoverImageHeight) = (document?.Identifier, document?.Width ?? 0, document?.Height ?? 0);
        }

        protected static void SetImage(TastingNotes tastingNotes, Document document)
        {
            (tastingNotes.Image, tastingNotes.ImageWidth, tastingNotes.ImageHeight) = (document?.Identifier, document?.Width ?? 0, document?.Height ?? 0);
        }

        private static async Task<Document> GetFirstImageAsync<TParent>(CellarChanges changes, TParent parent) where TParent : IPloudObject
        {
            IReadOnlyList<Document> documents = await changes.Reader.GetAllAsync<Document>(ParentColumn, new[] { parent.Identifier }, DocumentOrders);

            return documents.FirstOrDefault(document => document.Type == CellarEnums.ImageDocumentType && IsChildOf(document, CellarChanges.GetObjectType<TParent>()));
        }

        private static bool IsChildOf(Document document, PloudObjectType expectedType)
        {
            PloudObjectType parentType = (PloudObjectType)document.ParentType;

            return parentType == expectedType || parentType == PloudObjectType.Unknown || !Enum.IsDefined(parentType);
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

        private static async Task<IReadOnlyList<string>> DeleteChildDocumentsAsync(CellarChanges changes, PloudObjectType expectedType, IEnumerable<string> parents)
        {
            List<string> identifiers = new List<string>();

            foreach (Document document in await changes.Reader.GetAllAsync<Document>(ParentColumn, parents, Array.Empty<CellarOrder>()))
            {
                if (IsChildOf(document, expectedType))
                {
                    await changes.DeleteAsync(document);
                    identifiers.Add(document.Identifier);
                }
            }

            return identifiers;
        }

        private async Task CreateAsync(CellarChanges changes, CellarWriteOperation operation)
        {
            T ploudObject = await NewAsync(changes, operation.Identifier, InvalidOperation(CellarWriteOperation.IdentifierField));
            this.OnCreating(operation, ploudObject);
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
            await this.OnDeletedAsync(changes, ploudObject);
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
