using System.Collections.Generic;

namespace Ploc.Ploud.Api
{
    public sealed record CellarChangesModel(IReadOnlyList<SavedObjectModel> Saved, IReadOnlyList<DeletedObjectModel> Deleted);

    public sealed record SavedObjectModel(string Type, object Data);

    public sealed record DeletedObjectModel(string Type, string Id);
}
