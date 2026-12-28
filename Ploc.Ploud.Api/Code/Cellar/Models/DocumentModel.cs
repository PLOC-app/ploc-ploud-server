using Ploc.Ploud.Library;

namespace Ploc.Ploud.Api
{
    public sealed class DocumentModel : CellarObjectModel
    {
        public DocumentModel(Document document)
            : base(document)
        {
            this.Type = CellarEnums.DocumentType(document.Type);
            this.ContentType = CellarValues.Text(document.ContentType);
            this.Size = document.Length;
            this.Width = CellarValues.Number(document.Width);
            this.Height = CellarValues.Number(document.Height);
            this.Order = document.Order;
            this.Keywords = CellarValues.Text(document.Keywords);
            this.Tags = CellarValues.Text(document.Tags);
        }

        public DocumentParentModel Parent { get; init; }

        public string Type { get; }

        public string ContentType { get; }

        public long Size { get; }

        public int? Width { get; }

        public int? Height { get; }

        public int Order { get; }

        public string Keywords { get; }

        public string Tags { get; }
    }
}
