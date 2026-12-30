using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Ploc.Ploud.Api
{
    public sealed record CellarPageModel(IReadOnlyList<object> Items, int Page, int PageSize, int TotalItems, int TotalPages)
    {
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public IReadOnlyDictionary<string, string> Translations { get; init; }
    }
}
