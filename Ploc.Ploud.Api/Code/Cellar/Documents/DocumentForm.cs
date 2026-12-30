using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Net.Http.Headers;
using System;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;

namespace Ploc.Ploud.Api
{
    public sealed record DocumentForm(JsonElement Body, DocumentFile File)
    {
        public const string DataPart = "data";

        public const string FilePart = "file";

        private const string MultipartContentType = "multipart/form-data";

        public static bool IsUsed(HttpRequest request)
        {
            return MediaTypeHeaderValue.TryParse(request.ContentType, out MediaTypeHeaderValue contentType)
                && contentType.MediaType.Equals(MultipartContentType, StringComparison.OrdinalIgnoreCase);
        }

        public static async Task<DocumentForm> ReadAsync(HttpRequest request)
        {
            string boundary = HeaderUtilities.RemoveQuotes(MediaTypeHeaderValue.Parse(request.ContentType).Boundary).Value;

            if (string.IsNullOrEmpty(boundary))
            {
                throw InvalidBody();
            }

            using (MemoryStream body = await CellarBody.ReadBytesAsync(request, CellarBody.MaxLengthWithDocuments))
            {
                body.Position = 0;

                try
                {
                    return await ReadPartsAsync(new MultipartReader(boundary, body));
                }
                catch (Exception exception) when (exception is IOException or InvalidDataException)
                {
                    throw InvalidBody();
                }
            }
        }

        private static async Task<DocumentForm> ReadPartsAsync(MultipartReader reader)
        {
            JsonElement? data = null;
            DocumentFile file = null;
            MultipartSection section;

            while ((section = await reader.ReadNextSectionAsync()) != null)
            {
                string name = HeaderUtilities.RemoveQuotes(section.GetContentDispositionHeader()?.Name ?? default).Value;

                switch (name)
                {
                    case DataPart when data == null:
                        data = CellarBody.Parse(await ReadPartAsync(section));
                        break;
                    case FilePart when file == null:
                        file = new DocumentFile(await ReadPartAsync(section), section.ContentType);
                        break;
                    case DataPart or FilePart:
                        throw new CellarRequestException(CellarErrors.InvalidParameter, name);
                    case null:
                        throw InvalidBody();
                    default:
                        throw new CellarRequestException(CellarErrors.UnknownParameter, name);
                }
            }

            return new DocumentForm(
                data ?? throw new CellarRequestException(CellarErrors.InvalidParameter, DataPart),
                file ?? throw new CellarRequestException(CellarErrors.InvalidParameter, FilePart));
        }

        private static async Task<byte[]> ReadPartAsync(MultipartSection section)
        {
            using (MemoryStream part = new MemoryStream())
            {
                await section.Body.CopyToAsync(part);

                return part.ToArray();
            }
        }

        private static CellarRequestException InvalidBody()
        {
            return new CellarRequestException(CellarErrors.InvalidBody, null);
        }
    }
}
