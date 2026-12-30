using Ploc.Ploud.Library;
using System.Threading.Tasks;

namespace Ploc.Ploud.Api
{
    public sealed class BottleFormatEditor : ListItemEditor<BottleFormat>
    {
        public const double MaxVolume = 1000;

        protected override async Task ReadAsync(CellarChanges changes, CellarFields fields, BottleFormat bottleFormat, bool isNew)
        {
            await base.ReadAsync(changes, fields, bottleFormat, isNew);
            fields.Number("volume", 0, MaxVolume, value => bottleFormat.Volume = value);
        }

        protected override async Task OnDeletingAsync(CellarChanges changes, BottleFormat bottleFormat)
        {
            await UpdateLinkedAsync<Wine>(changes, "bottleformat", new[] { bottleFormat.Identifier }, wine => wine.BottleFormat = null);
            await base.OnDeletingAsync(changes, bottleFormat);
        }
    }
}
