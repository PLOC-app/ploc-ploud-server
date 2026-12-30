using System;
using System.Collections.Generic;

namespace Ploc.Ploud.Api
{
    public sealed record DocumentContent(byte[] Data, string ContentType, int Type, int Width, int Height)
    {
        private const string PdfContentType = "application/pdf";

        private const int PdfDocumentType = 3;

        private static readonly IReadOnlyDictionary<string, int> DocumentTypes = new Dictionary<string, int>
        {
            ["application/msword"] = 1,
            ["application/vnd.openxmlformats-officedocument.wordprocessingml.document"] = 1,
            ["application/vnd.ms-excel"] = 2,
            ["application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"] = 2,
            ["application/vnd.ms-powerpoint"] = 4,
            ["application/vnd.openxmlformats-officedocument.presentationml.presentation"] = 4,
            ["application/rtf"] = 6,
            ["text/rtf"] = 6,
            ["video/mp4"] = 7,
            ["video/quicktime"] = 7,
            ["text/html"] = 8,
            ["text/plain"] = 9,
            ["audio/mpeg"] = 10,
            ["audio/mp4"] = 10,
            ["audio/wav"] = 10,
            ["application/zip"] = 11
        };

        public static DocumentContent Create(byte[] data, string contentType)
        {
            ImageHeader image = ImageHeader.Read(data);

            if (image != null)
            {
                return new DocumentContent(data, image.ContentType, CellarEnums.ImageDocumentType, image.Width, image.Height);
            }

            if (data.AsSpan().StartsWith("%PDF-"u8))
            {
                return new DocumentContent(data, PdfContentType, PdfDocumentType, 0, 0);
            }

            string mediaType = contentType?.Split(';')[0].Trim().ToLowerInvariant() ?? string.Empty;

            return DocumentTypes.TryGetValue(mediaType, out int type) ? new DocumentContent(data, mediaType, type, 0, 0) : null;
        }
    }
}
