using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace Ploc.Ploud.Api
{
    public static class RackCopyName
    {
        private const int FirstNumber = 2;

        private const string NumberPrefix = " #";

        private static readonly Regex NumberedName = new Regex("^(?<name>.*?) ?#(?<number>[0-9]{1,6})$", RegexOptions.Singleline | RegexOptions.CultureInvariant);

        public static string Next(string name, IEnumerable<string> existingNames, int maxLength)
        {
            string baseName = Split(name).Name;
            int number = existingNames
                .Select(Split)
                .Where(existing => string.Equals(existing.Name, Shorten(baseName, existing.Number, maxLength), StringComparison.OrdinalIgnoreCase))
                .Select(existing => existing.Number + 1)
                .Append(FirstNumber)
                .Max();

            return string.Concat(Shorten(baseName, number, maxLength), GetSuffix(number)).Trim();
        }

        private static string Shorten(string baseName, int number, int maxLength)
        {
            int length = maxLength - GetSuffix(number).Length;

            if (baseName.Length <= length)
            {
                return baseName;
            }

            return baseName[..(char.IsHighSurrogate(baseName[length - 1]) ? length - 1 : length)].TrimEnd();
        }

        private static string GetSuffix(int number)
        {
            return string.Concat(NumberPrefix, number.ToString(CultureInfo.InvariantCulture));
        }

        private static (string Name, int Number) Split(string name)
        {
            string text = (name ?? string.Empty).Trim();
            Match match = NumberedName.Match(text);

            return match.Success
                ? (match.Groups["name"].Value.TrimEnd(), int.Parse(match.Groups["number"].Value, CultureInfo.InvariantCulture))
                : (text, 1);
        }
    }
}
