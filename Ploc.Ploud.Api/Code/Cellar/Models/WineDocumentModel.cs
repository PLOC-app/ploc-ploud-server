using System;

namespace Ploc.Ploud.Api
{
    public sealed record WineDocumentModel(string Id, string Type, long Size, int? Width, int? Height, DateTime? TimeCreated);
}
