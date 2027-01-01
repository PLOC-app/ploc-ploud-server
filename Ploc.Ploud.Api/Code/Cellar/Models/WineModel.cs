using Ploc.Ploud.Library;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

namespace Ploc.Ploud.Api
{
    public sealed class WineModel : CellarObjectModel, ITastingNotesSheets
    {
        public WineModel(Wine wine)
            : base(wine)
        {
            this.Cuvee = CellarValues.Text(wine.Cuvee);
            this.Vintage = CellarValues.Number(wine.Vintage);
            this.Grapes = CellarValues.Text(wine.Grapes);
            this.Bottles = wine.Bottles;
            this.InventoryMode = CellarEnums.InventoryMode(wine.InventoryMode);
            this.IsFavorite = wine.Favorite;
            this.IsPreSheet = wine.SheetState is WineSheetState.Pending or WineSheetState.Sending;
            this.Note = CellarValues.Number(wine.Note);
            this.EstimatePrice = CellarValues.Number(wine.EstimatePrice);
            this.Degree = CellarValues.Number(wine.Degree);
            this.DrinkPeriod = RangeModel<int>.Create(CellarValues.Number(wine.DrinkPeriodFrom), CellarValues.Number(wine.DrinkPeriodTo));
            this.Apogee = RangeModel<int>.Create(CellarValues.Number(wine.ApogeePeriodFrom), CellarValues.Number(wine.ApogeePeriodTo));
            this.Service = RangeModel<float>.Create(CellarValues.Number(wine.TemperatureFrom), CellarValues.Number(wine.TemperatureTo));
            this.Meals = CellarEnums.MealsOf(wine.Meals);
            this.Comments = CellarValues.Text(wine.Comments);
            this.Tags = CellarValues.Text(wine.Tags);
            this.Reference = CellarValues.Text(wine.Reference);
            this.ProductUrl = CellarValues.Text(wine.ProductUrl);
            this.Language = CellarValues.Text(wine.Language);
            this.Location = LocationModel.From(wine.Latitude, wine.Longitude);
            this.Image = ImageModel.From(wine.Image, wine.ImageWidth, wine.ImageHeight);
            this.CoverImage = ImageModel.From(wine.CoverImage, wine.CoverImageWidth, wine.CoverImageHeight);
        }

        public string Cuvee { get; }

        public int? Vintage { get; }

        public ReferenceModel Country { get; init; }

        public ReferenceModel Region { get; init; }

        public ReferenceModel Appellation { get; init; }

        public ReferenceModel Classification { get; init; }

        public ReferenceModel Color { get; init; }

        public ReferenceModel BottleFormat { get; init; }

        public ReferenceModel Owner { get; init; }

        public string Grapes { get; }

        public int Bottles { get; }

        public string InventoryMode { get; }

        public bool IsFavorite { get; }

        public bool IsPreSheet { get; }

        public int? Note { get; }

        public float? EstimatePrice { get; }

        public float? Degree { get; }

        public RangeModel<int> DrinkPeriod { get; }

        public RangeModel<int> Apogee { get; }

        public RangeModel<float> Service { get; }

        public IReadOnlyList<string> Meals { get; }

        public string Comments { get; }

        public string Tags { get; }

        public string Reference { get; }

        public string ProductUrl { get; }

        public string Language { get; }

        public LocationModel Location { get; }

        public ImageModel Image { get; }

        public ImageModel CoverImage { get; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public IReadOnlyList<WineRackItemModel> RackItems { get; init; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public IReadOnlyList<WineOrderModel> Orders { get; init; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public IReadOnlyList<WineTastingNotesModel> TastingNotes { get; init; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public IReadOnlyList<WineDocumentModel> Documents { get; init; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyOrder(4)]
        public IReadOnlyDictionary<string, string> Translations { get; set; }

        IEnumerable<IReadOnlyDictionary<string, IReadOnlyDictionary<string, object>>> ITastingNotesSheets.Sheets => this.TastingNotes?.Select(notes => notes.Fields) ?? [];
    }
}
