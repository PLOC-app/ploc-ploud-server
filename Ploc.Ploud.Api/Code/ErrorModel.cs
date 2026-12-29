using System.Text.Json.Serialization;

namespace Ploc.Ploud.Api
{
    public sealed record ErrorModel(
        string Status,
        string Error,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string Parameter,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] int? Operation,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] int? Count);
}
