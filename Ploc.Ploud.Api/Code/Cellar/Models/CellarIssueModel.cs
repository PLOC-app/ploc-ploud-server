using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Ploc.Ploud.Api
{
    public sealed record CellarIssueModel(string Code, string Severity, CellarIssueObjectModel Object, IReadOnlyDictionary<string, object> Details);

    public sealed record CellarIssueObjectModel(string Type, string Id, string Name)
    {
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public int? Vintage { get; init; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public ReferenceModel Color { get; init; }
    }
}
