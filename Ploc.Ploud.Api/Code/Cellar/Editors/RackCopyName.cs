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
                .Where(existing => string.Equals(existing.Name, baseName, StringComparison.OrdinalIgnoreCase))
                .Select(existing => existing.Number + 1)
                .Append(FirstNumber)
                .Max();
            string suffix = string.Concat(NumberPrefix, number.ToString(CultureInfo.InvariantCulture));

            if (baseName.Length + suffix.Length > maxLength)
            {
                baseName = baseName[..(maxLength - suffix.Length)];
            }

            return string.Concat(baseName, suffix).Trim();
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
