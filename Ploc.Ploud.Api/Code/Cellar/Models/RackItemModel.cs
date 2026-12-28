using Ploc.Ploud.Library;

namespace Ploc.Ploud.Api
{
    public sealed class RackItemModel : CellarObjectModel
    {
        public RackItemModel(RackItem rackItem)
            : base(rackItem)
        {
            this.Row = rackItem.Row;
            this.Column = rackItem.Column;
            this.Shape = CellarEnums.RackItemShape(rackItem.Type);
            this.Display = CellarEnums.RackItemDisplay(rackItem.Display);
            this.ContentAlignment = CellarEnums.RackItemAlignment(rackItem.ContentAlignment);
            this.Tags = CellarValues.Text(rackItem.Tags);
            this.QrCode = CellarValues.Text(rackItem.QrCode);
        }

        public ReferenceModel Rack { get; init; }

        public ReferenceModel Wine { get; init; }

        public int Row { get; }

        public int Column { get; }

        public RackCaptionModel Caption { get; init; }

        public string Shape { get; }

        public string Display { get; }

        public string ContentAlignment { get; }

        public string Tags { get; }

        public string QrCode { get; }
    }
}
