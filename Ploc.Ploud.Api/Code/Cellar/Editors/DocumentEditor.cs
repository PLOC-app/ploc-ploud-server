using Ploc.Ploud.Library;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Ploc.Ploud.Api
{
    public sealed class DocumentEditor : CellarEditor<Document>
    {
        private const string ParentField = "parent";

        private const string ParentTypeField = "type";

        private const string UsageField = "usage";

        public override bool CanUpdate => false;

        protected override void OnCreating(CellarWriteOperation operation, Document document)
        {
            DocumentContent content = operation.Content;
            document.Data = content.Data;
            document.Length = content.Data.Length;
            document.ContentType = content.ContentType;
            document.Type = content.Type;
            document.Width = content.Width;
            document.Height = content.Height;
        }

        protected override async Task InsertAsync(CellarChanges changes, CellarFields fields, Document document)
        {
            DocumentUsage usage = DocumentUsage.None;
            fields.Choice<DocumentUsage>(UsageField, CellarEnums.ParseDocumentUsage, value => usage = value);

            if (usage != DocumentUsage.None && document.Type != CellarEnums.ImageDocumentType)
            {
                throw fields.Invalid(UsageField);
            }

            await base.InsertAsync(changes, fields, document);

            if (document.ParentType == (int)PloudObjectType.Wine)
            {
                await UseAsync(changes, await changes.Reader.GetAsync<Wine>(document.Parent), document, usage);
            }
            else if (usage == DocumentUsage.CoverImage)
            {
                throw fields.Invalid(UsageField);
            }
            else if (document.Type == CellarEnums.ImageDocumentType)
            {
                TastingNotes tastingNotes = await changes.Reader.GetAsync<TastingNotes>(document.Parent);

                if (usage == DocumentUsage.Image || string.IsNullOrEmpty(tastingNotes.Image))
                {
                    SetImage(tastingNotes, document);
                    await changes.UpdateAsync(tastingNotes);
                }
            }
        }

        protected override async Task ReadAsync(CellarChanges changes, CellarFields fields, Document document, bool isNew)
        {
            ReadName(fields, document, isNew);
            document.Name = DocumentContent.GetFileName(document.Name, document.ContentType) ?? throw fields.Invalid("name");
            document.OriginalPath = document.Name;
            await ReadParentAsync(changes, fields, document);
            fields.Text("keywords", MaxTextLength, value => document.Keywords = value);
            fields.Text("tags", MaxTextLength, value => document.Tags = value);
        }

        protected override async Task OnDeletedAsync(CellarChanges changes, Document document)
        {
            string[] identifiers = { document.Identifier };

            await UnlinkDocumentsAsync(changes, identifiers);
            await DeleteDocumentsAsync<Document>(changes, identifiers);
        }

        private static async Task ReadParentAsync(CellarChanges changes, CellarFields fields, Document document)
        {
            CellarFields parent = fields.TakeObject(ParentField) ?? throw fields.Invalid(ParentField);

            switch (parent.TakeText(ParentTypeField))
            {
                case "wine":
                    document.ParentType = (int)PloudObjectType.Wine;
                    document.Parent = await ReadReferenceAsync<Wine>(changes, parent, CellarWriteOperation.IdentifierField, null);
                    break;
                case "tastingNote":
                    document.ParentType = (int)PloudObjectType.TastingNotes;
                    document.Parent = await ReadReferenceAsync<TastingNotes>(changes, parent, CellarWriteOperation.IdentifierField, null);
                    break;
                default:
                    throw parent.Invalid(ParentTypeField);
            }

            if (document.Parent == null)
            {
                throw parent.Invalid(CellarWriteOperation.IdentifierField);
            }

            parent.RejectOthers();
            IReadOnlyList<Document> siblings = await changes.Reader.GetAllAsync<Document>(ParentField, new[] { document.Parent }, Array.Empty<CellarOrder>());
            document.Order = siblings.Where(sibling => sibling.ParentType == document.ParentType).Select(sibling => sibling.Order).DefaultIfEmpty().Max() + 1;
        }

        private static Task UseAsync(CellarChanges changes, Wine wine, Document document, DocumentUsage usage)
        {
            if (usage == DocumentUsage.Image)
            {
                SetImage(wine, document);
            }
            else if (usage == DocumentUsage.CoverImage)
            {
                SetCoverImage(wine, document);
            }

            return changes.UpdateAsync(wine);
        }
    }
}
