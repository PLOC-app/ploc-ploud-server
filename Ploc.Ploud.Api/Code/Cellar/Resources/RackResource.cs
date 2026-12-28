using Ploc.Ploud.Library;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Ploc.Ploud.Api
{
    public sealed class RackResource : CellarResource<Rack>
    {
        public override string Name => "racks";

        public override string SingularName => "rack";

        protected override Task<IReadOnlyList<object>> MapAsync(ICellarReader reader, IReadOnlyList<Rack> racks, IReadOnlySet<string> includes)
        {
            return Task.FromResult<IReadOnlyList<object>>(racks.Select(rack => new RackModel(rack)).ToList());
        }
    }
}
