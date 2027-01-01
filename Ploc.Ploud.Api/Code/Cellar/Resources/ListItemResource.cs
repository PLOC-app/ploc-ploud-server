using Ploc.Ploud.Library;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Ploc.Ploud.Api
{
    public abstract class ListItemResource<T> : CellarResource<T> where T : ListItem, new()
    {
        protected override Task<IReadOnlyList<object>> MapAsync(ICellarReader reader, IReadOnlyList<T> listItems, IReadOnlySet<string> includes)
        {
            return Task.FromResult<IReadOnlyList<object>>(listItems.Select(this.Map).ToList());
        }

        protected virtual CellarObjectModel Map(T listItem)
        {
            return new CellarObjectModel(listItem);
        }
    }
}
