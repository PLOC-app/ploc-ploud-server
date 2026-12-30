using System;
using System.Buffers.Binary;

namespace Ploc.Ploud.Api
{
    public sealed record ImageHeader(string ContentType, int Width, int Height)
    {
        private const int MaxHeicHeaderLength = 256 * 1024;

        private const int BoxHeaderLength = 8;

        private static ReadOnlySpan<byte> PngSignature => new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };

        private static ReadOnlySpan<byte> JpegSignature => new byte[] { 0xFF, 0xD8, 0xFF };

        private static ReadOnlySpan<byte> LossyWebpSignature => new byte[] { 0x9D, 0x01, 0x2A };

        public static ImageHeader Read(ReadOnlySpan<byte> data)
        {
            ImageHeader header = ReadPng(data) ?? ReadJpeg(data) ?? ReadGif(data) ?? ReadWebp(data) ?? ReadHeic(data);

            return header?.Width > 0 && header.Height > 0 ? header : null;
        }

        private static ImageHeader ReadPng(ReadOnlySpan<byte> data)
        {
            return data.Length >= 24 && data.StartsWith(PngSignature)
                ? new ImageHeader("image/png", BinaryPrimitives.ReadInt32BigEndian(data[16..]), BinaryPrimitives.ReadInt32BigEndian(data[20..]))
                : null;
        }

        private static ImageHeader ReadGif(ReadOnlySpan<byte> data)
        {
            return data.Length >= 10 && (data.StartsWith("GIF87a"u8) || data.StartsWith("GIF89a"u8))
                ? new ImageHeader("image/gif", BinaryPrimitives.ReadUInt16LittleEndian(data[6..]), BinaryPrimitives.ReadUInt16LittleEndian(data[8..]))
                : null;
        }

        private static ImageHeader ReadJpeg(ReadOnlySpan<byte> data)
        {
            if (!data.StartsWith(JpegSignature))
            {
                return null;
            }

            int position = 2;

            while (position + 9 <= data.Length && data[position] == 0xFF)
            {
                byte marker = data[position + 1];

                if (marker == 0xFF)
                {
                    position++;
                }
                else if (marker is 0x01 or (>= 0xD0 and <= 0xD7))
                {
                    position += 2;
                }
                else if (marker is >= 0xC0 and <= 0xCF and not 0xC4 and not 0xC8 and not 0xCC)
                {
                    return new ImageHeader("image/jpeg", BinaryPrimitives.ReadUInt16BigEndian(data[(position + 7)..]), BinaryPrimitives.ReadUInt16BigEndian(data[(position + 5)..]));
                }
                else
                {
                    position += 2 + BinaryPrimitives.ReadUInt16BigEndian(data[(position + 2)..]);
                }
            }

            return null;
        }

        private static ImageHeader ReadWebp(ReadOnlySpan<byte> data)
        {
            if (data.Length < 30 || !data.StartsWith("RIFF"u8) || !data[8..].StartsWith("WEBP"u8))
            {
                return null;
            }

            ReadOnlySpan<byte> chunk = data[12..];

            if (chunk.StartsWith("VP8X"u8))
            {
                return CreateWebp(1 + ReadUInt24(data[24..]), 1 + ReadUInt24(data[27..]));
            }

            if (chunk.StartsWith("VP8L"u8) && data[20] == 0x2F)
            {
                uint size = BinaryPrimitives.ReadUInt32LittleEndian(data[21..]);

                return CreateWebp(1 + (int)(size & 0x3FFF), 1 + (int)((size >> 14) & 0x3FFF));
            }

            return chunk.StartsWith("VP8 "u8) && data[23..].StartsWith(LossyWebpSignature)
                ? CreateWebp(BinaryPrimitives.ReadUInt16LittleEndian(data[26..]) & 0x3FFF, BinaryPrimitives.ReadUInt16LittleEndian(data[28..]) & 0x3FFF)
                : null;
        }

        private static ImageHeader ReadHeic(ReadOnlySpan<byte> data)
        {
            if (data.Length < 16 || !data[4..].StartsWith("ftyp"u8) || !HasHeicBrand(data))
            {
                return null;
            }

            ReadOnlySpan<byte> remaining = data[..Math.Min(data.Length, MaxHeicHeaderLength)];
            ImageHeader largest = null;
            int index;

            while ((index = remaining.IndexOf("ispe"u8)) >= 0 && index + 16 <= remaining.Length)
            {
                int width = BinaryPrimitives.ReadInt32BigEndian(remaining[(index + 8)..]);
                int height = BinaryPrimitives.ReadInt32BigEndian(remaining[(index + 12)..]);

                if (width > 0 && height > 0 && (largest == null || (long)width * height > (long)largest.Width * largest.Height))
                {
                    largest = new ImageHeader("image/heic", width, height);
                }

                remaining = remaining[(index + 4)..];
            }

            return largest;
        }

        private static bool HasHeicBrand(ReadOnlySpan<byte> data)
        {
            long boxLength = Math.Min(BinaryPrimitives.ReadUInt32BigEndian(data), (uint)data.Length);

            for (int position = BoxHeaderLength; position + 4 <= boxLength; position += 4)
            {
                ReadOnlySpan<byte> brand = data.Slice(position, 4);

                if (brand.SequenceEqual("heic"u8) || brand.SequenceEqual("heix"u8) || brand.SequenceEqual("heim"u8) || brand.SequenceEqual("heis"u8))
                {
                    return true;
                }
            }

            return false;
        }

        private static ImageHeader CreateWebp(int width, int height)
        {
            return new ImageHeader("image/webp", width, height);
        }

        private static int ReadUInt24(ReadOnlySpan<byte> data)
        {
            return data[0] | (data[1] << 8) | (data[2] << 16);
        }
    }
}
