using Ploc.Ploud.Library;
using System.Collections.Generic;

namespace Ploc.Ploud.Api
{
    public sealed class RackModel : CellarObjectModel
    {
        public RackModel(Rack rack)
            : base(rack)
        {
            this.Model = CellarValues.Text(rack.Model);
            this.Rows = rack.Rows;
            this.Columns = rack.Columns;
            this.Legend = CellarEnums.RackLegend(rack.Legend);
            this.Naming = CellarEnums.RackNaming(rack.Naming);
            this.RowLabelOffset = rack.CustomNamingY;
            this.ColumnLabelOffset = rack.CustomNamingX;
            this.Intervals = RackIntervalModel.Parse(rack.Intervals);
            this.Comments = CellarValues.Text(rack.Comments);
        }

        public string Model { get; }

        public int Rows { get; }

        public int Columns { get; }

        public string Legend { get; }

        public string Naming { get; }

        public int RowLabelOffset { get; }

        public int ColumnLabelOffset { get; }

        public IReadOnlyList<RackIntervalModel> Intervals { get; }

        public string Comments { get; }
    }
}
