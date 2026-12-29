using System.Collections.Generic;

namespace Ploc.Ploud.Library
{
    public sealed record CellarRow<T>(T Value, IReadOnlyList<string> UnreadableProperties) where T : IPloudObject;
}
