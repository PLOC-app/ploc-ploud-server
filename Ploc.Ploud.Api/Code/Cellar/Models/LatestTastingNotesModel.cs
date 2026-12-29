using System;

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
        string Comments,
        string Place,
        string People,
        string Meals,
        LatestWineReferenceModel Wine);
}
