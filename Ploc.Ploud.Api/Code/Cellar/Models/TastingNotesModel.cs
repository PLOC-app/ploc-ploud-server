using Ploc.Ploud.Library;
using System;

namespace Ploc.Ploud.Api
{
    public sealed class TastingNotesModel : CellarObjectModel
    {
        public TastingNotesModel(TastingNotes tastingNotes)
            : base(tastingNotes)
        {
            TastingNotesFields fields = TastingNotesFields.Parse(tastingNotes.Fields);

            this.Date = CellarValues.Date(tastingNotes.When);
            this.Note = CellarValues.Number(tastingNotes.Note);
            this.Vintage = CellarValues.Number(tastingNotes.Vintage);
            this.Mood = CellarEnums.Mood(tastingNotes.Mood);
            this.Color = TastingNotesColorModel.From(tastingNotes.Red, tastingNotes.Green, tastingNotes.Blue, tastingNotes.OcColor);
            this.Comments = fields.Comments;
            this.Place = fields.Place;
            this.People = fields.People;
            this.Meals = fields.Meals;
            this.Template = CellarEnums.TastingNotesTemplate(tastingNotes.LocalTemplateIdentifier);
            this.Sheet = fields.Sheet;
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

        public string Comments { get; }

        public string Place { get; }

        public string People { get; }

        public string Meals { get; }

        public string Template { get; }

        public TastingNotesSheetModel Sheet { get; }

        public string Source { get; }

        public string SourceName { get; }

        public string Language { get; }

        public LocationModel Location { get; }

        public ImageModel Image { get; }
    }
}
