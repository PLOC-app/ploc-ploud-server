using System.Collections.Generic;

namespace Ploc.Ploud.Library
{
    public sealed record CellarEntry(string Identifier, IReadOnlyList<string> Values);
}
