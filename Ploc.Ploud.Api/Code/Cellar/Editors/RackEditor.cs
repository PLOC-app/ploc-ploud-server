using Ploc.Ploud.Library;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Ploc.Ploud.Api
{
    public sealed class RackEditor : CellarEditor<Rack>
    {
        public const int MaxRows = 50;

        public const int MaxColumns = 50;

        private const int MaxNamingOffset = 200;

        private const string RowsField = "rows";

        private const string ColumnsField = "columns";

        private const string NameField = "name";

        private const string RackItemsField = "rackItems";

        private const string PopulateRackItemsField = "populateRackItems";

        private const string IntervalsField = "intervals";

        private const string IntervalTypeField = "type";

        private const string IntervalValueField = "value";

        public static async Task DuplicateAsync(CellarChanges changes, string identifier)
        {
            Rack source = await changes.Reader.GetAsync<Rack>(identifier) ?? throw new CellarNotFoundException(CellarErrors.ObjectNotFound);
            IReadOnlyList<Rack> racks = await changes.Reader.GetPartialAsync<Rack>(new[] { NameField });
            Rack rack = await NewAsync(changes, null, null);
            rack.Name = RackCopyName.Next(source.Name, racks.Select(existing => existing.Name), MaxTitleLength);
            rack.Model = source.Model;
            rack.Comments = source.Comments;
            rack.Rows = source.Rows;
            rack.Columns = source.Columns;
            rack.SizeMode = source.SizeMode;
            rack.Legend = source.Legend;
            rack.Naming = source.Naming;
            rack.CustomNamingX = source.CustomNamingX;
            rack.CustomNamingY = source.CustomNamingY;
            rack.Intervals = source.Intervals;
            await changes.CreateAsync(rack);

            IReadOnlyList<RackItem> rackItems = await RackItemEditor.GetAllAsync(changes, source);
            await RackItemEditor.CopyAllAsync(changes, rack, rackItems.Where(source.Contains).DistinctBy(rackItem => (rackItem.Row, rackItem.Column)));
        }

        protected override async Task InsertAsync(CellarChanges changes, CellarFields fields, Rack rack)
        {
            bool isAutomatic = false;
            fields.Boolean(PopulateRackItemsField, value => isAutomatic = value);
            IReadOnlyList<CellarFields> rackItems = fields.TakeObjects(RackItemsField);

            if (isAutomatic ? rackItems != null : rackItems == null || rackItems.Count == 0)
            {
                throw fields.Invalid(RackItemsField);
            }

            await base.InsertAsync(changes, fields, rack);

            if (isAutomatic)
            {
                await PopulateAsync(changes, fields, rack, Array.Empty<RackItem>());

                return;
            }

            if (!changes.TryReserveRackItems(rackItems.Count))
            {
                throw fields.Invalid(RackItemsField);
            }

            await RackItemEditor.CreateAllAsync(changes, rack, rackItems);
        }

        protected override async Task SaveAsync(CellarChanges changes, CellarFields fields, Rack rack)
        {
            int rows = rack.Rows;
            int columns = rack.Columns;
            bool isAutomatic = false;
            fields.Boolean(PopulateRackItemsField, value => isAutomatic = value);
            await base.SaveAsync(changes, fields, rack);

            if (rack.Rows < rows || rack.Columns < columns)
            {
                await RackItemEditor.DeleteAllAsync(changes, (await RackItemEditor.GetAllAsync(changes, rack)).Where(rackItem => !rack.Contains(rackItem)).ToList());
            }

            if (isAutomatic)
            {
                await PopulateAsync(changes, fields, rack, await RackItemEditor.GetAllAsync(changes, rack));
            }
        }

        protected override async Task OnDeletingAsync(CellarChanges changes, Rack rack)
        {
            await RackItemEditor.DeleteAllAsync(changes, await RackItemEditor.GetAllAsync(changes, rack));
            await DeleteDocumentsAsync<Rack>(changes, new[] { rack.Identifier });
        }

        protected override Task ReadAsync(CellarChanges changes, CellarFields fields, Rack rack, bool isNew)
        {
            fields.RequiredText(NameField, MaxTitleLength, value => rack.Name = value);

            if (isNew && rack.Name == null)
            {
                throw fields.Invalid(NameField);
            }

            int rows = rack.Rows;
            int columns = rack.Columns;

            if (isNew || fields.Contains(RowsField))
            {
                fields.RequiredInteger(RowsField, 1, Math.Max(MaxRows, rows), value => rack.Rows = value);
            }

            if (isNew || fields.Contains(ColumnsField))
            {
                fields.RequiredInteger(ColumnsField, 1, Math.Max(MaxColumns, columns), value => rack.Columns = value);
            }

            fields.Text("model", MaxTitleLength, value => rack.Model = value);
            fields.Text("comments", MaxTextLength, value => rack.Comments = value);

            if (isNew)
            {
                rack.Legend = RackLegendType.BothNumeric;
                rack.Naming = RackNamingType.Default;
            }

            fields.Choice("gridLabel", CellarEnums.ParseRackLegend, value => rack.Legend = value, RackLegendType.BothNumeric);
            fields.Choice("gridDirection", CellarEnums.ParseRackNaming, value => rack.Naming = value, RackNamingType.Default);
            fields.Object("gridCustomNaming", () => (rack.CustomNamingX, rack.CustomNamingY) = (0, 0), naming =>
            {
                naming.Integer("x", 0, MaxNamingOffset, value => rack.CustomNamingX = value);
                naming.Integer("y", 0, MaxNamingOffset, value => rack.CustomNamingY = value);
            });

            if (fields.Contains(IntervalsField))
            {
                rack.Intervals = ReadIntervals(fields, rack);
            }
            else if (rack.Rows < rows || rack.Columns < columns)
            {
                rack.Intervals = RackIntervalModel.Format(RackIntervalModel.Parse(rack.Intervals).Where(interval => interval.Value < GetSize(rack, interval.Type)));
            }

            return Task.CompletedTask;
        }

        private static async Task PopulateAsync(CellarChanges changes, CellarFields fields, Rack rack, IReadOnlyList<RackItem> rackItems)
        {
            HashSet<(int, int)> positions = rackItems.Where(rack.Contains).Select(rackItem => (rackItem.Row, rackItem.Column)).ToHashSet();

            if (!changes.TryReserveRackItems(rack.Rows * rack.Columns - positions.Count))
            {
                throw fields.Invalid(PopulateRackItemsField);
            }

            await RackItemEditor.PopulateAsync(changes, rack, positions);
        }

        private static int GetSize(Rack rack, string intervalType)
        {
            return CellarEnums.ParseRackInterval(intervalType) switch
            {
                RackIntervalType.Row => rack.Rows,
                RackIntervalType.Column => rack.Columns,
                _ => 0
            };
        }

        private static string ReadIntervals(CellarFields fields, Rack rack)
        {
            HashSet<RackIntervalModel> intervals = new HashSet<RackIntervalModel>();

            foreach (CellarFields interval in fields.TakeObjects(IntervalsField))
            {
                RackIntervalType type = CellarEnums.ParseRackInterval(interval.TakeText(IntervalTypeField)) ?? throw interval.Invalid(IntervalTypeField);
                string typeName = CellarEnums.RackInterval(type);
                int position = 0;
                interval.RequiredInteger(IntervalValueField, 0, GetSize(rack, typeName) - 1, value => position = value);
                interval.RejectOthers();

                if (!intervals.Add(new RackIntervalModel(typeName, position)))
                {
                    throw interval.Invalid(IntervalValueField);
                }
            }

            return RackIntervalModel.Format(intervals);
        }
    }
}
