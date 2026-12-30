using Microsoft.AspNetCore.Http;
using System;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;

namespace Ploc.Ploud.Api
{
    public static class CellarBody
    {
        public const int MaxLength = 1024 * 1024;

        public const int MaxLengthWithDocuments = MaxLength + (DocumentQuota.MaxLength + 2) / 3 * 4;

        private const int BufferLength = 16 * 1024;

        private static readonly JsonDocumentOptions Options = new JsonDocumentOptions
        {
            AllowDuplicateProperties = false
        };

        public static async Task<JsonElement> ReadAsync(HttpRequest request, int maxLength = MaxLength)
        {
            if (!request.HasJsonContentType())
            {
                throw new CellarException(StatusCodes.Status415UnsupportedMediaType, CellarErrors.InvalidBody);
            }

            using (MemoryStream body = await ReadBytesAsync(request, maxLength))
            {
                return Parse(body.GetBuffer().AsMemory(0, (int)body.Length));
            }
        }

        public static async Task<MemoryStream> ReadBytesAsync(HttpRequest request, int maxLength)
        {
            MemoryStream body = new MemoryStream();
            byte[] buffer = new byte[BufferLength];
            int length;

            while ((length = await request.Body.ReadAsync(buffer, request.HttpContext.RequestAborted)) > 0)
            {
                if (body.Length + length > maxLength)
                {
                    throw new CellarException(StatusCodes.Status413PayloadTooLarge, CellarErrors.BodyTooLarge);
                }

                body.Write(buffer, 0, length);
            }

            return body;
        }

        public static JsonElement Parse(ReadOnlyMemory<byte> body)
        {
            try
            {
                using (JsonDocument document = JsonDocument.Parse(body, Options))
                {
                    return document.RootElement.Clone();
                }
            }
            catch (Exception exception) when (exception is JsonException or InvalidOperationException)
            {
                throw new CellarRequestException(CellarErrors.InvalidBody, null);
            }
        }
    }
}
