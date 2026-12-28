using System.Collections.Generic;

namespace Ploc.Ploud.Api
{
    public sealed record CellarPageModel(IReadOnlyList<object> Items, int Page, int PageSize, int TotalItems, int TotalPages);
}
