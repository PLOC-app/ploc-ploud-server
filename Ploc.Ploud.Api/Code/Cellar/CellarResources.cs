using System;
using System.Collections.Generic;
using System.Linq;

namespace Ploc.Ploud.Api
{
    public static class CellarResources
    {
        private static readonly IReadOnlyList<ICellarResource> All = new ICellarResource[]
        {
            new WineResource(),
            new RackResource(),
            new RackItemResource(),
            new TastingNotesResource(),
            new OrderResource(),
            new DocumentResource(),
            new CountryResource(),
            new RegionResource(),
            new AppellationResource(),
            new ClassificationResource(),
            new ColorResource(),
            new GrapesResource(),
            new BottleFormatResource(),
            new OwnerResource(),
            new VendorResource()
        };

        public static ICellarResource Get(string name)
        {
            return All.FirstOrDefault(resource => resource.Name == name) ?? throw new CellarNotFoundException(CellarErrors.UnknownType);
        }

        public static ICellarResource GetSingular(string name)
        {
            return All.FirstOrDefault(resource => resource.SingularName == name) ?? throw new CellarNotFoundException(CellarErrors.UnknownType);
        }

        public static bool IsSingularName(string name)
        {
            return All.Any(resource => resource.SingularName == name);
        }

        public static ICellarResource Get(Type objectType)
        {
            return All.First(resource => resource.ObjectType == objectType);
        }
    }
}
