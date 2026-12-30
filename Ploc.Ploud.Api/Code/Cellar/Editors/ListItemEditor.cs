using Ploc.Ploud.Library;
using System.Threading.Tasks;

namespace Ploc.Ploud.Api
{
    public abstract class ListItemEditor<T> : CellarEditor<T> where T : ListItem, new()
    {
        protected override Task ReadAsync(CellarChanges changes, CellarFields fields, T listItem, bool isNew)
        {
            ReadName(fields, listItem, isNew);

            return Task.CompletedTask;
        }

        protected override Task OnDeletingAsync(CellarChanges changes, T listItem)
        {
            return DeleteDocumentsAsync<T>(changes, new[] { listItem.Identifier });
        }
    }
}
