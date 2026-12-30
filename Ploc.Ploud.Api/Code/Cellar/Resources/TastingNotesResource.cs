using Ploc.Ploud.Library;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Ploc.Ploud.Api
{
    public sealed class TastingNotesResource : CellarResource<TastingNotes>
    {
        public override string Name => "tasting-notes";

        public override string SingularName => "tastingNote";

        public override StatsSource Stats => TastingNotesStats.Source;

        protected override IReadOnlyList<CellarOrder> Orders { get; } = new[] { new CellarOrder("date", true) };

        public override bool HasTastingNotes(IReadOnlySet<string> includes)
        {
            return true;
        }

        protected override async Task<IReadOnlySet<string>> GetMatchesAsync(ICellarReader reader, StatsRequest request)
        {
            return (await TastingNotesStats.GetRowsAsync(reader, request)).Select(row => row.TastingNotes.Identifier).ToHashSet(StringComparer.Ordinal);
        }

        protected override async Task<IReadOnlyList<object>> MapAsync(ICellarReader reader, IReadOnlyList<TastingNotes> tastingNotes, IReadOnlySet<string> includes)
        {
            IReadOnlyDictionary<string, string> wineNames = await reader.GetNamesAsync<Wine>(tastingNotes.Select(notes => notes.Wine));

            return tastingNotes.Select(notes => new TastingNotesModel(notes)
            {
                Wine = ReferenceModel.From(notes.Wine, wineNames)
            }).ToList();
        }
    }
}
