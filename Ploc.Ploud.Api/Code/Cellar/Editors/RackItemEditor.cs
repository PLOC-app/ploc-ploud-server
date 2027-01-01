using Ploc.Ploud.Library;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Ploc.Ploud.Api
{
    public sealed class RackItemEditor : CellarEditor<RackItem>
    {
        private const string WineField = "wine";

        private const string MoveToField = "moveTo";

        private const string OrderField = "order";

        private const string RackField = "rack";

        private const string ShapeField = "shape";

        private const string RowField = "row";

        private const string ColumnField = "column";

        public static Task<IReadOnlyList<RackItem>> GetAllAsync(CellarChanges changes, Rack rack)
        {
            return changes.Reader.GetAllAsync<RackItem>(RackField, new[] { rack.Identifier }, Array.Empty<CellarOrder>());
        }

        public static async Task PopulateAsync(CellarChanges changes, Rack rack, IReadOnlySet<(int Row, int Column)> positions)
        {
            for (int row = 0; row < rack.Rows; row++)
            {
                for (int column = 0; column < rack.Columns; column++)
                {
                    if (positions.Contains((row, column)))
                    {
                        continue;
                    }

                    RackItem rackItem = await NewAsync(changes, null, null);
                    SetDefaults(rackItem, rack);
                    rackItem.Row = row;
                    rackItem.Column = column;
                    await changes.CreateAsync(rackItem);
                }
            }
        }

        public static async Task CreateAllAsync(CellarChanges changes, Rack rack, IReadOnlyList<CellarFields> rackItems)
        {
            HashSet<(int, int)> positions = new HashSet<(int, int)>();

            foreach (CellarFields fields in rackItems)
            {
                string identifier = fields.TakeText(CellarWriteOperation.IdentifierField);
                RackItem rackItem = await NewAsync(changes, identifier, fields.Invalid(CellarWriteOperation.IdentifierField));
                await ReadNewAsync(changes, fields, rackItem, rack, positions);
                fields.RejectOthers();
                await changes.CreateAsync(rackItem);
            }
        }

        public static async Task CopyAllAsync(CellarChanges changes, Rack rack, IEnumerable<RackItem> rackItems)
        {
            foreach (RackItem source in rackItems)
            {
                RackItem rackItem = await NewAsync(changes, null, null);
                rackItem.Rack = rack.Identifier;
                rackItem.Row = source.Row;
                rackItem.Column = source.Column;
                rackItem.Type = source.Type;
                rackItem.Display = source.Display;
                rackItem.ContentAlignment = source.ContentAlignment;
                await changes.CreateAsync(rackItem);
            }
        }

        public static async Task DeleteAllAsync(CellarChanges changes, IReadOnlyList<RackItem> rackItems)
        {
            await DeleteDocumentsAsync<RackItem>(changes, rackItems.Select(rackItem => rackItem.Identifier));

            foreach (RackItem rackItem in rackItems)
            {
                RejectOccupied(rackItem);
                await changes.DeleteAsync(rackItem);
            }
        }

        protected override Task OnDeletingAsync(CellarChanges changes, RackItem rackItem)
        {
            RejectOccupied(rackItem);

            return DeleteDocumentsAsync<RackItem>(changes, new[] { rackItem.Identifier });
        }

        protected override async Task ReadAsync(CellarChanges changes, CellarFields fields, RackItem rackItem, bool isNew)
        {
            if (isNew)
            {
                Rack rack = await changes.Reader.GetAsync<Rack>(await ReadReferenceAsync<Rack>(changes, fields, RackField, null)) ?? throw fields.Invalid(RackField);
                HashSet<(int, int)> positions = (await GetAllAsync(changes, rack)).Select(item => (item.Row, item.Column)).ToHashSet();
                await ReadNewAsync(changes, fields, rackItem, rack, positions);

                if (!changes.TryReserveRackItems(1))
                {
                    throw fields.Invalid(RackField);
                }

                return;
            }

            ReadDetails(fields, rackItem);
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

        private static async Task ReadNewAsync(CellarChanges changes, CellarFields fields, RackItem rackItem, Rack rack, HashSet<(int, int)> positions)
        {
            SetDefaults(rackItem, rack);
            fields.RequiredInteger(RowField, 0, rack.Rows - 1, value => rackItem.Row = value);
            fields.RequiredInteger(ColumnField, 0, rack.Columns - 1, value => rackItem.Column = value);

            if (!positions.Add((rackItem.Row, rackItem.Column)))
            {
                throw fields.Invalid(ColumnField);
            }

            fields.Choice(ShapeField, CellarEnums.ParseRackItemShape, value => rackItem.Type = value == RackItemType.Round ? value : throw fields.Invalid(ShapeField), RackItemType.Round);
            ReadDetails(fields, rackItem);
            rackItem.Wine = await ReadReferenceAsync<Wine>(changes, fields, WineField, null);

            if (rackItem.Wine != null)
            {
                changes.IncludePlacedBottles(rackItem.Wine);
            }
        }

        private static void ReadDetails(CellarFields fields, RackItem rackItem)
        {
            fields.Choice("display", CellarEnums.ParseRackItemDisplay, value => rackItem.Display = value, RackItemDisplayType.Default);
            fields.Choice("contentAlignment", CellarEnums.ParseRackItemAlignment, value => rackItem.ContentAlignment = value, RackItemContentAlignment.MiddleCenter);
            fields.Text("tags", MaxTextLength, value => rackItem.Tags = value);
            fields.Text("qrCode", MaxTitleLength, value => rackItem.QrCode = value);
        }

        private static void RejectOccupied(RackItem rackItem)
        {
            if (CellarValues.Text(rackItem.Wine) != null)
            {
                throw new CellarConflictException(CellarErrors.SlotOccupied);
            }
        }

        private static void SetDefaults(RackItem rackItem, Rack rack)
        {
            rackItem.Rack = rack.Identifier;
            rackItem.Type = RackItemType.Round;
            rackItem.Display = RackItemDisplayType.Default;
            rackItem.ContentAlignment = RackItemContentAlignment.MiddleCenter;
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
