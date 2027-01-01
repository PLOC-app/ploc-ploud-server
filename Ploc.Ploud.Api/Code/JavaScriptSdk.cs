using Microsoft.Net.Http.Headers;
using System;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;

namespace Ploc.Ploud.Api
{
    internal static class JavaScriptSdk
    {
        public const string ContentType = "text/javascript; charset=utf-8";

        private const string ResourceName = "Sdk.ploud.js";

        public static readonly byte[] Content = ReadContent();

        public static readonly EntityTagHeaderValue EntityTag = new EntityTagHeaderValue(string.Concat("\"", Convert.ToHexString(SHA256.HashData(Content)), "\""));

        public static readonly string Version = typeof(JavaScriptSdk).Assembly.GetName().Version.ToString(3);

        private static byte[] ReadContent()
        {
            using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(ResourceName))
            using (MemoryStream content = new MemoryStream())
            {
                stream.CopyTo(content);

                return content.ToArray();
            }
        }
    }
}
