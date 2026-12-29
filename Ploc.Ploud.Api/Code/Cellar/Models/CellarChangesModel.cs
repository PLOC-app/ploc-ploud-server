using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Ploc.Ploud.Api
{
    public sealed record CellarChangesModel(IReadOnlyList<SavedObjectModel> Saved, IReadOnlyList<DeletedObjectModel> Deleted)
    {
        [JsonIgnore]
        public bool IsEmpty => this.Saved.Count == 0 && this.Deleted.Count == 0;
    }

    public sealed record SavedObjectModel(string Type, object Data);

    public sealed record DeletedObjectModel(string Type, string Id);
}
