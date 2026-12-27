using System;

namespace Ploc.Ploud.Api
{
    public sealed record LatestTastingNotesModel(string Id, string Name, int? Vintage, DateTime? Date, int? Note, ReferenceModel Wine);
}
