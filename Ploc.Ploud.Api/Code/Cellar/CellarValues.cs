using System;
using System.Linq;

namespace Ploc.Ploud.Api
{
    public static class CellarValues
    {
        public const string ListSeparator = ",";

        private const int ColorLength = 7;

        private const int MinYear = 1900;

        private const string DefaultCurrency = "EUR";

        public static string Text(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value;
        }

        public static int? Number(int value)
        {
            return value == 0 ? null : value;
        }

        public static float? Number(float value)
        {
            return value == 0 ? null : value;
        }

        public static double? Number(double value)
        {
            return value == 0 ? null : value;
        }

        public static float? Price(float value)
        {
            return value > 0 ? value : null;
        }

        public static double? Amount(float unitPrice, int purchases)
        {
            return unitPrice > 0 && purchases > 0 ? Math.Round((double)unitPrice * purchases, 2) : null;
        }

        public static DateTime? Date(DateTime value)
        {
            return value == DateTime.UnixEpoch || value.Year < MinYear ? null : value;
        }

        public static string Currency(string value)
        {
            string code = value?.Trim();

            return code?.Length == 3 && code.All(char.IsAsciiLetter) ? code.ToUpperInvariant() : DefaultCurrency;
        }

        public static bool IsCurrency(string value)
        {
            return value.Length == 3 && value.All(char.IsAsciiLetterUpper);
        }

        public static DateTime Seconds(DateTime value)
        {
            return value.AddTicks(-(value.Ticks % TimeSpan.TicksPerSecond));
        }

        public static string Color(int red, int green, int blue)
        {
            return IsColorComponent(red) && IsColorComponent(green) && IsColorComponent(blue) ? $"#{red:x2}{green:x2}{blue:x2}" : null;
        }

        public static (int Red, int Green, int Blue)? ParseColor(string value)
        {
            if (value?.Length != ColorLength || value[0] != '#' || !value.Skip(1).All(char.IsAsciiHexDigit))
            {
                return null;
            }

            byte[] components = Convert.FromHexString(value.AsSpan(1));

            return (components[0], components[1], components[2]);
        }

        private static bool IsColorComponent(int value)
        {
            return value >= byte.MinValue && value <= byte.MaxValue;
        }
    }
}
