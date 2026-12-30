using Ploc.Ploud.Library;
using System.Threading.Tasks;

namespace Ploc.Ploud.Api
{
    public sealed class ClassificationEditor : ListItemEditor<Classification>
    {
        protected override async Task OnDeletingAsync(CellarChanges changes, Classification classification)
        {
            await UpdateLinkedAsync<Wine>(changes, "classification", new[] { classification.Identifier }, wine => wine.Classification = null);
            await base.OnDeletingAsync(changes, classification);
        }
    }
}
