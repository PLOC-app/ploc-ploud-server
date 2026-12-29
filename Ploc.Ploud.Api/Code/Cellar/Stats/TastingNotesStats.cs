using Ploc.Ploud.Library;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Ploc.Ploud.Api
{
    public static class TastingNotesStats
    {
        public const string FieldsColumn = "fields";

        private static readonly IReadOnlyList<string> Columns = new[] { "wine", "note", "vintage", "date", "mood", "source", "lid" };

        private static readonly StatsMeasure Count = new StatsMeasure("tastingNotes", rows => rows.Count);

        public static StatsSource Source { get; } = new StatsSource(
            TastingNotesAxes.All,
            new[]
            {
                Count,
                new StatsMeasure("rated", rows => GetNotes(rows).Count()),
                new StatsMeasure("averageNote", GetAverage),
                new StatsMeasure("minNote", rows => GetNotes(rows).Min()),
                new StatsMeasure("maxNote", rows => GetNotes(rows).Max()),
                StatsMeasure.LastDate
            },
            Count,
            new HashSet<string>
            {
                StatsParameters.GroupBy,
                StatsParameters.Sort,
                StatsParameters.Limit,
                StatsParameters.From,
                StatsParameters.To,
                StatsParameters.TimeZone
            });

        public static async Task<TastingNotesStatsModel> GetAsync(ICellarReader reader, StatsRequest request)
        {
            IReadOnlyList<StatsRow> rows = await GetRowsAsync(reader, request);
            StatsResult result = await new StatsCalculator(request).GetResultAsync(reader, rows);

            return new TastingNotesStatsModel(
                request.GroupBy.Select(axis => axis.Name).ToList(),
                request.IsOverlapping,
                request.Calendar.TimeZone.Id,
                result.Total,
                result.GroupCount,
                result.Groups);
        }

        public static async Task<IReadOnlyList<StatsRow>> GetRowsAsync(ICellarReader reader, StatsRequest request)
        {
            IEnumerable<string> columns = request.Axes.Any(axis => axis.Columns.Contains(FieldsColumn)) ? Columns.Append(FieldsColumn) : Columns;
            IReadOnlyList<TastingNotes> tastingNotes = await reader.GetPartialAsync<TastingNotes>(columns.ToList());
            IReadOnlyDictionary<string, Wine> wines = await WineStats.GetWinesAsync(reader, request);

            return tastingNotes
                .Select(notes => CreateRow(notes, wines, request))
                .Where(row => request.IsInPeriod(row.LocalDate) && request.IsMatch(row))
                .ToList();
        }

        private static StatsRow CreateRow(TastingNotes notes, IReadOnlyDictionary<string, Wine> wines, StatsRequest request)
        {
            Wine wine = wines.GetValueOrDefault(notes.Wine ?? string.Empty);
            DateTime? localDate = request.Calendar.GetLocalDate(notes.When);

            return new StatsRow(wine ?? new Wine { Identifier = notes.Wine }, localDate?.Year)
            {
                IsWineMissing = wine == null,
                Date = CellarValues.Date(notes.When),
                LocalDate = localDate,
                TastingNotes = notes,
                TastingNotesFields = TastingNotesFields.Parse(notes.Fields)
            };
        }

        private static IEnumerable<double?> GetNotes(IReadOnlyCollection<StatsRow> rows)
        {
            return rows.Where(row => row.TastingNotes.Note > 0).Select(row => (double?)row.TastingNotes.Note);
        }

        private static double? GetAverage(IReadOnlyCollection<StatsRow> rows)
        {
            double? average = GetNotes(rows).Average();

            return average == null ? null : Math.Round(average.Value, 2);
        }
    }
}
