using System;
using System.Collections.Generic;

namespace Ploc.Ploud.Api
{
    public sealed record LatestTastingNotesModel(
        string Id,
        string Name,
        int? Vintage,
        DateTime? Date,
        int? Note,
        string Mood,
        TastingNotesColorModel Color,
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, object>> Fields,
        LatestWineReferenceModel Wine);
}
