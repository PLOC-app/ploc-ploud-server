using Ploc.Ploud.Library;
using System.Threading.Tasks;

namespace Ploc.Ploud.Api
{
    public sealed class RackItemEditor : CellarEditor<RackItem>
    {
        private const string WineField = "wine";

        private const string MoveToField = "moveTo";

        private const string OrderField = "order";

        protected override bool IsUpdateOnly => true;

        protected override async Task ReadAsync(CellarChanges changes, CellarFields fields, RackItem rackItem, bool isNew)
        {
            string currentWine = CellarValues.Text(rackItem.Wine);
            string target = null;

            if (fields.Contains(MoveToField))
            {
                fields.Text(MoveToField, MaxTitleLength, value => target = value ?? throw fields.Invalid(MoveToField));

                if (fields.Contains(WineField))
                {
                    throw fields.Invalid(WineField);
                }

                if (fields.Contains(OrderField))
                {
                    throw fields.Invalid(OrderField);
                }

                await MoveAsync(changes, fields, rackItem, currentWine, target);

                return;
            }

            string wine = await ReadReferenceAsync<Wine>(changes, fields, WineField, currentWine);
            CellarFields order = fields.TakeObject(OrderField);

            if (wine == currentWine)
            {
                if (order != null)
                {
                    throw fields.Invalid(OrderField);
                }

                return;
            }

            if (wine != null)
            {
                if (currentWine != null)
                {
                    throw new CellarConflictException(CellarErrors.SlotOccupied);
                }

                if (!await IsInsideRackAsync(changes, rackItem))
                {
                    throw fields.Invalid(WineField);
                }

                changes.IncludePlacedBottles(wine);
            }

            rackItem.Wine = wine;

            if (order != null)
            {
                string orderWine = wine ?? currentWine;

                if (await changes.Reader.GetAsync<Wine>(orderWine) == null)
                {
                    throw fields.Invalid(OrderField);
                }

                await OrderEditor.CreateForBottleAsync(changes, order, orderWine, wine != null);
            }
        }

        private static async Task MoveAsync(CellarChanges changes, CellarFields fields, RackItem source, string wine, string targetIdentifier)
        {
            RackItem target = await changes.Reader.GetAsync<RackItem>(targetIdentifier);

            if (wine == null || target == null || target.Identifier == source.Identifier || !await IsInsideRackAsync(changes, target))
            {
                throw fields.Invalid(MoveToField);
            }

            if (CellarValues.Text(target.Wine) != null)
            {
                throw new CellarConflictException(CellarErrors.SlotOccupied);
            }

            source.Wine = null;
            target.Wine = wine;
            await changes.UpdateAsync(target);
        }

        private static async Task<bool> IsInsideRackAsync(CellarChanges changes, RackItem rackItem)
        {
            Rack rack = await changes.Reader.GetAsync<Rack>(rackItem.Rack);

            return rack != null && rack.Contains(rackItem);
        }
    }
}
