using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Ploc.Ploud.Api
{
    public sealed partial class StatsText : IEquatable<StatsText>
    {
        private readonly string text;

        private StatsText(string text)
        {
            this.text = text;
        }

        public static StatsText Parse(string value)
        {
            string text = Spaces().Replace(value ?? string.Empty, " ").Trim();

            return text.Length == 0 ? null : new StatsText(text);
        }

        public static IReadOnlyCollection<StatsText> Split(string value)
        {
            return Distinct((value ?? string.Empty).Split(CellarValues.ListSeparator));
        }

        public static IReadOnlyCollection<StatsText> SplitGrapes(string value)
        {
            return Distinct(GrapeSeparator().Split(value ?? string.Empty).Select(grape => GrapePercentage().Replace(grape, string.Empty)));
        }

        public bool Equals(StatsText other)
        {
            return other != null && CellarSearch.Comparer.Equals(CellarSearch.Normalize(this.text), CellarSearch.Normalize(other.text));
        }

        public override bool Equals(object obj)
        {
            return this.Equals(obj as StatsText);
        }

        public override int GetHashCode()
        {
            return CellarSearch.Comparer.GetHashCode(CellarSearch.Normalize(this.text));
        }

        public override string ToString()
        {
            return this.text;
        }

        private static IReadOnlyCollection<StatsText> Distinct(IEnumerable<string> values)
        {
            return values.Select(Parse).Where(text => text != null).Distinct().ToList();
        }

        [GeneratedRegex(@"\s+")]
        private static partial Regex Spaces();

        [GeneratedRegex(@"(?<!\d)" + CellarValues.ListSeparator + "|" + CellarValues.ListSeparator + @"(?!\d)")]
        private static partial Regex GrapeSeparator();

        [GeneratedRegex(@"^\s*\d+(?:[.,]\d+)?\s*%|\(?\d+(?:[.,]\d+)?\s*%\)?\s*$")]
        private static partial Regex GrapePercentage();
    }
}
