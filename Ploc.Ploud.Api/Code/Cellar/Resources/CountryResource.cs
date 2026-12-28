using Ploc.Ploud.Library;

namespace Ploc.Ploud.Api
{
    public sealed class CountryResource : ListItemResource<Country>
    {
        public override string Name => "countries";

        public override string SingularName => "country";
    }
}
