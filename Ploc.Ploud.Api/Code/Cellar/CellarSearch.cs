using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Ploc.Ploud.Api
{
    public sealed class CellarSearch
    {
        public const int MinLength = 2;

        public const int MaxLength = 100;

        private const CompareOptions Options = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;

        private static readonly CompareInfo CompareInfo = CultureInfo.InvariantCulture.CompareInfo;

        private readonly string[] words;

        private CellarSearch(string[] words)
        {
            this.words = words;
        }

        public static IComparer<string> Comparer { get; } = StringComparer.Create(CultureInfo.InvariantCulture, Options);

        public static CellarSearch Parse(string value)
        {
            string text = value.Trim();

            return text.Length < MinLength || text.Length > MaxLength
                ? null
                : new CellarSearch(Normalize(text).Split((char[])null, StringSplitOptions.RemoveEmptyEntries));
        }

        public bool IsMatch(IEnumerable<string> values)
        {
            string text = Normalize(string.Join(' ', values));

            return this.words.All(word => CompareInfo.IndexOf(text, word, Options) >= 0);
        }

        private static string Normalize(string value)
        {
            return value.Replace('\u2019', '\'');
        }
    }
}
