using Ploc.Ploud.Library;
using System.Collections.Generic;

namespace Ploc.Ploud.Api
{
    public sealed class CellarDocumentContent
    {
        private const string AttachmentContentType = "application/octet-stream";

        private static readonly IReadOnlyDictionary<string, string> InlineContentTypes = new Dictionary<string, string>
        {
            ["image/jpeg"] = "image/jpeg",
            ["image/jpg"] = "image/jpeg",
            ["image/png"] = "image/png",
            ["image/webp"] = "image/webp",
            ["image/gif"] = "image/gif",
            ["image/heic"] = "image/heic"
        };

        public CellarDocumentContent(Document document, byte[] data)
        {
            this.Data = data;

            if (InlineContentTypes.TryGetValue(document.ContentType?.Trim().ToLowerInvariant() ?? string.Empty, out string contentType))
            {
                this.ContentType = contentType;
            }
            else
            {
                this.ContentType = AttachmentContentType;
                this.FileName = CellarValues.Text(document.Name) ?? document.Identifier;
            }
        }

        public byte[] Data { get; }

        public string ContentType { get; }

        public string FileName { get; }
    }
}
