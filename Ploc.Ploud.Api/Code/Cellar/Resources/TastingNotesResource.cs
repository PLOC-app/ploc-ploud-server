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

        public override IReadOnlyDictionary<string, Func<string, CellarCondition>> Filters { get; } = new Dictionary<string, Func<string, CellarCondition>>
        {
            ["wine"] = CellarFilters.Identifier("wine")
        };

        protected override IReadOnlyList<CellarOrder> Orders { get; } = new[] { new CellarOrder("date", true) };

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
