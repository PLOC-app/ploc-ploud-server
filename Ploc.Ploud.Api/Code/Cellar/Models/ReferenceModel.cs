using Ploc.Ploud.Library;
using System.Collections.Generic;

namespace Ploc.Ploud.Api
{
    public sealed record ReferenceModel(string Id, string Name)
    {
        public static ReferenceModel From(string identifier, IReadOnlyDictionary<string, string> names)
        {
            return string.IsNullOrEmpty(identifier) ? null : new ReferenceModel(identifier, CellarValues.Text(names.GetValueOrDefault(identifier)));
        }

        public static ReferenceModel From(string identifier, IReadOnlyDictionary<string, Rack> racks)
        {
            return string.IsNullOrEmpty(identifier) ? null : new ReferenceModel(identifier, CellarValues.Text(racks.GetValueOrDefault(identifier)?.Name));
        }
    }
}
