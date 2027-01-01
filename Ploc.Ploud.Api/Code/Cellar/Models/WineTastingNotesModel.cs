using System;
using System.Collections.Generic;

namespace Ploc.Ploud.Api
{
    public sealed record WineTastingNotesModel(
        string Id,
        string Name,
        DateTime? Date,
        int? Note,
        int? Vintage,
        string Mood,
        TastingNotesColorModel Color,
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, object>> Fields,
        ImageModel Image);
}
