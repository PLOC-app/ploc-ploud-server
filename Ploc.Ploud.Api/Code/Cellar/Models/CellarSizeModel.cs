using System;
using System.Globalization;
using System.Text.Json.Serialization;

namespace Ploc.Ploud.Api
{
    public sealed record CellarSizeModel(long Before, long After)
    {
        private static readonly string[] Units = { "KB", "MB", "GB" };

        public double Gain
        {
            get
            {
                return Math.Round((this.Before - this.After) * 100.0 / this.Before, 1);
            }
        }

        [JsonConverter(typeof(ReadableTextConverter))]
        public string Text
        {
            get
            {
                return this.Before == this.After
                    ? $"{Format(this.Before)} (unchanged)"
                    : string.Create(CultureInfo.InvariantCulture, $"{Format(this.Before)} -> {Format(this.After)} (-{this.Gain:0.0}%)");
            }
        }

        private static string Format(long size)
        {
            double value = size / 1000.0;
            int unit = 0;

            while (Math.Round(value, 1) >= 1000 && unit < Units.Length - 1)
            {
                value /= 1000;
                unit++;
            }

            return string.Create(CultureInfo.InvariantCulture, $"{value:0.0} {Units[unit]}");
        }
    }
}
