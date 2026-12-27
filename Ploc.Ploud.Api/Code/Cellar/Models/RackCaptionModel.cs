using Ploc.Ploud.Library;
using System.Globalization;

namespace Ploc.Ploud.Api
{
    public sealed record RackCaptionModel(string Full, string Row, string Column)
    {
        private const int LetterCount = 26;

        public static RackCaptionModel From(Rack rack, int row, int column)
        {
            if (rack == null)
            {
                return null;
            }

            bool isRowReversed = rack.Naming is not (RackNamingType.Default or RackNamingType.ReverseX);
            bool isColumnReversed = rack.Naming is not (RackNamingType.Default or RackNamingType.ReverseY);
            int rowIndex = rack.CustomNamingY + (isRowReversed ? rack.Rows - row - 1 : row);
            int columnIndex = rack.CustomNamingX + (isColumnReversed ? rack.Columns - column - 1 : column);

            return rack.Legend switch
            {
                RackLegendType.BothLetter => Create(GetLetters(rowIndex), GetLetters(columnIndex)),
                RackLegendType.BothNumeric => Create(GetNumber(rowIndex), GetNumber(columnIndex)),
                RackLegendType.LetterOnXNumericOnY => Create(GetNumber(rowIndex), GetLetters(columnIndex)),
                RackLegendType.NumericOnXLetterOnY => Create(GetLetters(rowIndex), GetNumber(columnIndex)),
                _ => null
            };
        }

        private static RackCaptionModel Create(string row, string column)
        {
            return row == null || column == null ? null : new RackCaptionModel(string.Concat(row, ";", column), row, column);
        }

        private static string GetNumber(int index)
        {
            return (index + 1).ToString(CultureInfo.InvariantCulture);
        }

        private static string GetLetters(int index)
        {
            if (index < 0)
            {
                return null;
            }

            string letters = string.Empty;

            for (int i = index; i >= 0; i = i / LetterCount - 1)
            {
                letters = string.Concat((char)('A' + i % LetterCount), letters);
            }

            return letters;
        }
    }
}
