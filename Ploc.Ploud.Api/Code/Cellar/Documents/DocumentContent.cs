using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Ploc.Ploud.Api
{
    public sealed record DocumentContent(byte[] Data, string ContentType, int Type, int Width, int Height)
    {
        private const string PdfContentType = "application/pdf";

        private const int PdfDocumentType = 3;

        private const int MaxFileNameLength = 240;

        private const string ReservedCharacters = "/\\:*?\"<>|";

        private static readonly char[] EdgeCharacters = { ' ', '\u00a0', '.' };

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

        private static readonly IReadOnlyDictionary<string, string[]> FileExtensions = new Dictionary<string, string[]>
        {
            ["application/msword"] = new[] { ".doc" },
            ["application/vnd.openxmlformats-officedocument.wordprocessingml.document"] = new[] { ".docx" },
            ["application/vnd.ms-excel"] = new[] { ".xls" },
            ["application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"] = new[] { ".xlsx" },
            ["application/vnd.ms-powerpoint"] = new[] { ".ppt" },
            ["application/vnd.openxmlformats-officedocument.presentationml.presentation"] = new[] { ".pptx" },
            ["application/rtf"] = new[] { ".rtf" },
            ["text/rtf"] = new[] { ".rtf" },
            ["video/mp4"] = new[] { ".mp4", ".m4v" },
            ["video/quicktime"] = new[] { ".mov" },
            ["text/html"] = new[] { ".html", ".htm" },
            ["text/plain"] = new[] { ".txt" },
            ["audio/mpeg"] = new[] { ".mp3" },
            ["audio/mp4"] = new[] { ".m4a", ".mp4" },
            ["audio/wav"] = new[] { ".wav" },
            ["application/zip"] = new[] { ".zip" },
            ["image/jpeg"] = new[] { ".jpg", ".jpeg" },
            ["image/png"] = new[] { ".png" },
            ["image/gif"] = new[] { ".gif" },
            ["image/webp"] = new[] { ".webp" },
            ["image/heic"] = new[] { ".heic", ".heif" },
            ["application/pdf"] = new[] { ".pdf" }
        };

        public static string GetFileName(string name, string contentType)
        {
            string fileName = string.Concat(name.Select(character => char.IsControl(character) || ReservedCharacters.Contains(character) ? '-' : character)).Trim(EdgeCharacters);

            if (fileName.Length == 0)
            {
                return null;
            }

            string[] extensions = FileExtensions[contentType];
            string currentExtension = Path.GetExtension(fileName);
            bool hasExtension = extensions.Contains(currentExtension, StringComparer.OrdinalIgnoreCase);
            bool isConverted = !hasExtension && IsImage(contentType) && FileExtensions.Any(type => IsImage(type.Key) && type.Value.Contains(currentExtension, StringComparer.OrdinalIgnoreCase));
            string title = hasExtension || isConverted ? Path.GetFileNameWithoutExtension(fileName) : fileName;
            string extension = hasExtension ? currentExtension : extensions[0];

            return string.Concat(Shorten(title, MaxFileNameLength - extension.Length).TrimEnd(EdgeCharacters), extension);
        }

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

        private static bool IsImage(string contentType)
        {
            return contentType.StartsWith("image/", StringComparison.Ordinal);
        }

        private static string Shorten(string text, int maxLength)
        {
            int length = 0;

            return string.Concat(text.EnumerateRunes().TakeWhile(rune => (length += rune.Utf8SequenceLength) <= maxLength));
        }
    }
}
