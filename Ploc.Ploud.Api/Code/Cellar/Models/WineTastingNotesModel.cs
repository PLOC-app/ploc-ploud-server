using System;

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
        ImageModel Image);
}
