using ImageMagick;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Ploc.Ploud.Api
{
    public static class ImageConverter
    {
        public const int MaxSideLength = 1024;

        public const int MaxPixels = 100_000_000;

        public const int JpegQuality = 80;

        private const int MaxDecodedSideLength = MaxSideLength * 2;

        private const int MaxConversions = 1;

        private const ulong MaxMemory = 256 * 1024 * 1024;

        private const string HeicContentType = "image/heic";

        private const string JpegContentType = "image/jpeg";

        private static readonly SemaphoreSlim Conversions = new SemaphoreSlim(MaxConversions);

        static ImageConverter()
        {
            ResourceLimits.Memory = MaxMemory;
        }

        public static async Task<DocumentContent> FitAsync(DocumentContent content)
        {
            if ((long)content.Width * content.Height > MaxPixels)
            {
                throw DocumentQuota.TooLarge();
            }

            MagickFormat format = GetFormat(content.ContentType);

            if (Math.Max(content.Width, content.Height) <= MaxSideLength && content.ContentType != HeicContentType && IsUpright(content.Data, format))
            {
                return content;
            }

            await Conversions.WaitAsync();

            try
            {
                return await Task.Run(() => Convert(content, format));
            }
            catch (MagickException)
            {
                return null;
            }
            finally
            {
                Conversions.Release();
            }
        }

        private static DocumentContent Convert(DocumentContent content, MagickFormat format)
        {
            MagickReadSettings settings = new MagickReadSettings { Format = format };

            if (Math.Max(content.Width, content.Height) > MaxDecodedSideLength)
            {
                settings.SetDefine(MagickFormat.Jpeg, "size", $"{MaxDecodedSideLength}x{MaxDecodedSideLength}");
            }

            using (MagickImage image = new MagickImage(content.Data, settings))
            {
                image.AutoOrient();
                image.Resize(new MagickGeometry(MaxSideLength, MaxSideLength) { Greater = true });

                if (!image.TransformColorSpace(ColorProfiles.SRGB))
                {
                    image.ColorSpace = ColorSpace.sRGB;
                }

                image.BackgroundColor = MagickColors.White;
                image.Alpha(AlphaAction.Remove);
                image.Strip();
                image.Quality = JpegQuality;

                return new DocumentContent(image.ToByteArray(MagickFormat.Jpeg), JpegContentType, content.Type, (int)image.Width, (int)image.Height);
            }
        }

        private static bool IsUpright(byte[] data, MagickFormat format)
        {
            try
            {
                return new MagickImageInfo(data, new MagickReadSettings { Format = format }).Orientation is Orientation.Undefined or Orientation.TopLeft;
            }
            catch (MagickException)
            {
                return true;
            }
        }

        private static MagickFormat GetFormat(string contentType)
        {
            return contentType switch
            {
                HeicContentType => MagickFormat.Heic,
                JpegContentType => MagickFormat.Jpeg,
                "image/png" => MagickFormat.Png,
                "image/gif" => MagickFormat.Gif,
                _ => MagickFormat.WebP
            };
        }
    }
}
