using Ploc.Ploud.Library;
using System.Threading.Tasks;

namespace Ploc.Ploud.Api
{
    public sealed class ColorEditor : ListItemEditor<Color>
    {
        private const string HexField = "hex";

        protected override async Task ReadAsync(CellarChanges changes, CellarFields fields, Color color, bool isNew)
        {
            await base.ReadAsync(changes, fields, color, isNew);

            if (isNew)
            {
                color.OcColor = CellarEnums.MiscColorFamily;

                if (!fields.Contains(HexField))
                {
                    throw fields.Invalid(HexField);
                }
            }

            fields.RequiredText(HexField, MaxTitleLength, value => (color.Red, color.Green, color.Blue) = CellarValues.ParseColor(value) ?? throw fields.Invalid(HexField));
            fields.Choice("ocValue", CellarEnums.ParseColorFamily, value => color.OcColor = value, CellarEnums.MiscColorFamily);
        }

        protected override async Task OnDeletingAsync(CellarChanges changes, Color color)
        {
            await UpdateLinkedAsync<Wine>(changes, "color", new[] { color.Identifier }, wine => wine.Color = null);
            await base.OnDeletingAsync(changes, color);
        }
    }
}
