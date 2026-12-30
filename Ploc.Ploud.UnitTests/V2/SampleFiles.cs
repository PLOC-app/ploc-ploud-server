using System;
using System.IO;
using System.Linq;
using System.Text;

namespace Ploc.Ploud.UnitTests.V2
{
    public static class SampleFiles
    {
        public static readonly byte[] Png = Join("89504E470D0A1A0A0000000D49484452", "00000320", "00000258", "0806000000");

        public static readonly byte[] Gif = Join("474946383961", "2003", "5802", "0000");

        public static readonly byte[] Jpeg = Join("FFD8", "FFE00004AAAA", "FF01", "FFFFC40004BBBB", "FFC2000B08", "0258", "0320", "03000000");

        public static readonly byte[] LossyWebp = Join(Hex("RIFF"), "00000000", Hex("WEBPVP8 "), "00000000", "000000", "9D012A", "2043", "5842");

        public static readonly byte[] LosslessWebp = Join(Hex("RIFF"), "00000000", Hex("WEBPVP8L"), "00000000", "2F", "1FC39500", "0000000000");

        public static readonly byte[] ExtendedWebp = Join(Hex("RIFF"), "00000000", Hex("WEBPVP8X"), "0A000000", "00000000", "1F0300", "570200");

        public static readonly byte[] Heic = Join(
            "00000018", Hex("ftypmif1"), "00000000", Hex("mif1heic"),
            "00000014", Hex("ispe"), "00000000", "00000200", "00000200",
            "00000014", Hex("ispe"), "00000000", "00000320", "00000258",
            "00000014", Hex("ispe"), "00000000", "000000A0", "00000078");

        public static readonly byte[] Avif = Join(
            "00000018", Hex("ftypavif"), "00000000", Hex("avifmif1"),
            "00000014", Hex("ispe"), "00000000", "00000320", "00000258");

        public static readonly byte[] EmptyPng = Join("89504E470D0A1A0A0000000D49484452", "00000000", "00000258", "0806000000");

        public static readonly byte[] TruncatedJpeg = Join("FFD8", "FFE00004AAAA", "FFDA");

        public static readonly byte[] HeicWithoutSize = Join("00000018", Hex("ftypheic"), "00000000", Hex("mif1heic"));

        public static readonly byte[] Pdf = Encoding.ASCII.GetBytes("%PDF-1.7 test");

        public static readonly byte[] Text = Encoding.UTF8.GetBytes("Une note");

        public static byte[] Get(string name)
        {
            return (byte[])typeof(SampleFiles).GetField(name).GetValue(null);
        }

        public static byte[] Load(string name)
        {
            using Stream stream = typeof(SampleFiles).Assembly.GetManifestResourceStream(string.Concat("Ploc.Ploud.UnitTests.Resources.", name));
            using MemoryStream data = new MemoryStream();
            stream.CopyTo(data);

            return data.ToArray();
        }

        private static string Hex(string text)
        {
            return Convert.ToHexString(Encoding.ASCII.GetBytes(text));
        }

        private static byte[] Join(params string[] parts)
        {
            return parts.SelectMany(Convert.FromHexString).ToArray();
        }
    }
}
