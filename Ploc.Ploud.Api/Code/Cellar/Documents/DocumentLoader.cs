using Ploc.Ploud.Library;
using System;
using System.IO;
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

            if (fields.Contains(ContentField) == fields.Contains(UrlField))
            {
                throw fields.Invalid(ContentField);
            }

            string source = fields.Contains(UrlField) ? UrlField : ContentField;
            (byte[] data, string detectedContentType) = source == UrlField ? await this.DownloadAsync(fields, quota) : (fields.TakeBytes(ContentField), null);

            if (data.Length == 0)
            {
                throw fields.Invalid(source);
            }

            quota.Use(data.Length);
            DocumentContent content = DocumentContent.Create(data, contentType ?? detectedContentType) ?? throw fields.Invalid(ContentTypeField);

            return operation with { Content = content };
        }

        private async Task<(byte[] Data, string ContentType)> DownloadAsync(CellarFields fields, DocumentQuota quota)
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
