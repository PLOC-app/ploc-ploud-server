using Ploc.Ploud.Library;
using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Ploc.Ploud.Api
{
    public sealed class TastingNotesModel : CellarObjectModel, ITastingNotesSheets
    {
        public TastingNotesModel(TastingNotes tastingNotes)
            : base(tastingNotes)
        {
            this.Date = CellarValues.Date(tastingNotes.When);
            this.Note = CellarValues.Number(tastingNotes.Note);
            this.Vintage = CellarValues.Number(tastingNotes.Vintage);
            this.Mood = CellarEnums.Mood(tastingNotes.Mood);
            this.Color = TastingNotesColorModel.From(tastingNotes.Red, tastingNotes.Green, tastingNotes.Blue, tastingNotes.OcColor);
            this.Template = CellarEnums.TastingNotesTemplate(tastingNotes.LocalTemplateIdentifier);
            this.Fields = TastingNotesFields.Parse(tastingNotes.Fields).ToModel();
            this.Source = CellarEnums.TastingNotesSource(tastingNotes.Source);
            this.SourceName = CellarValues.Text(tastingNotes.SourceName);
            this.Language = CellarValues.Text(tastingNotes.Language);
            this.Location = LocationModel.From(tastingNotes.Latitude, tastingNotes.Longitude);
            this.Image = ImageModel.From(tastingNotes.Image, tastingNotes.ImageWidth, tastingNotes.ImageHeight);
        }

        public ReferenceModel Wine { get; init; }

        public DateTime? Date { get; }

        public int? Note { get; }

        public int? Vintage { get; }

        public string Mood { get; }

        public TastingNotesColorModel Color { get; }

        public string Template { get; }

        public IReadOnlyDictionary<string, IReadOnlyDictionary<string, object>> Fields { get; }

        public string Source { get; }

        public string SourceName { get; }

        public string Language { get; }

        public LocationModel Location { get; }

        public ImageModel Image { get; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyOrder(4)]
        public IReadOnlyDictionary<string, string> Translations { get; set; }

        IEnumerable<IReadOnlyDictionary<string, IReadOnlyDictionary<string, object>>> ITastingNotesSheets.Sheets => [this.Fields];
    }
}
