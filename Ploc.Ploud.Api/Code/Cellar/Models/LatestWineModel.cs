using System;

namespace Ploc.Ploud.Api
{
    public sealed record LatestWineModel(string Id, string Name, int? Vintage, DateTime? TimeCreated);
}
