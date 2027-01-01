using Ploc.Ploud.Library;
using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;

namespace Ploc.Ploud.Api
{
    public sealed class DocumentLoader
    {
        private const int MaxUrlLength = 2048;

        private const int MaxContentTypeLength = 255;

        private const string ContentField = "content";

        private const string ContentTypeField = "contentType";

        private const string UrlField = "url";

        private readonly DocumentDownloader documentDownloader;

        public DocumentLoader(DocumentDownloader documentDownloader)
        {
            this.documentDownloader = documentDownloader;
        }

        public static bool IsNeeded(CellarWriteOperation operation)
        {
            return operation.Action == CellarWriteAction.Create && operation.Resource.ObjectType == typeof(Document);
        }

        public async Task<CellarWriteOperation> LoadAsync(CellarWriteOperation operation, DocumentQuota quota)
        {
            CellarFields fields = operation.Fields;
            string contentType = null;
            fields.Text(ContentTypeField, MaxContentTypeLength, value => contentType = value);

            string source = GetSource(operation);
            DocumentFile file = source switch
            {
                DocumentForm.FilePart => operation.File,
                UrlField => await this.DownloadAsync(fields, quota),
                _ => new DocumentFile(fields.TakeBytes(ContentField), null)
            };

            if (file.Data.Length == 0)
            {
                throw fields.Invalid(source);
            }

            quota.Use(file.Data.Length);
            DocumentContent content = DocumentContent.Create(file.Data, contentType ?? file.ContentType) ?? throw fields.Invalid(ContentTypeField);

            if (content.Type == CellarEnums.ImageDocumentType)
            {
                content = await ImageConverter.FitAsync(content, quota.RequestCancellationToken) ?? throw fields.Invalid(ContentTypeField);
            }

            return operation with { Content = content };
        }

        private static string GetSource(CellarWriteOperation operation)
        {
            string[] sources = new[] { ContentField, UrlField }
                .Where(operation.Fields.Contains)
                .Concat(operation.File == null ? Array.Empty<string>() : new[] { DocumentForm.FilePart })
                .ToArray();

            return sources.Length == 1 ? sources[0] : throw operation.Fields.Invalid(ContentField);
        }

        private async Task<DocumentFile> DownloadAsync(CellarFields fields, DocumentQuota quota)
        {
            string text = fields.TakeText(UrlField);

            if (text.Length > MaxUrlLength
                || !Uri.TryCreate(text, UriKind.Absolute, out Uri url)
                || (url.Scheme != Uri.UriSchemeHttps && url.Scheme != Uri.UriSchemeHttp)
                || url.UserInfo.Length > 0)
            {
                throw fields.Invalid(UrlField);
            }

            try
            {
                return await this.documentDownloader.DownloadAsync(url, quota);
            }
            catch (Exception exception) when (exception is HttpRequestException or OperationCanceledException or IOException)
            {
                throw fields.Invalid(UrlField, CellarErrors.DownloadFailed);
            }
        }
    }
}
