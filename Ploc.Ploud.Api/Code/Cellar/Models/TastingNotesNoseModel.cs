using System.Collections.Generic;

namespace Ploc.Ploud.Api
{
    public sealed record TastingNotesNoseModel(string Impression, string Intensity, IReadOnlyList<AromaModel> Aromas);
}
