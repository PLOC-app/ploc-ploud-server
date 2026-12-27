using Ploc.Ploud.Library;
using System;

namespace Ploc.Ploud.Api
{
    public sealed class TastingNotesModel : CellarObjectModel
    {
        public TastingNotesModel(TastingNotes tastingNotes)
            : base(tastingNotes)
        {
            this.Date = CellarValues.Date(tastingNotes.When);
            this.Note = CellarValues.Number(tastingNotes.Note);
            this.Vintage = CellarValues.Number(tastingNotes.Vintage);
            this.Mood = CellarEnums.Mood(tastingNotes.Mood);
            this.Color = tastingNotes.Red == 0 && tastingNotes.Green == 0 && tastingNotes.Blue == 0 ? null : CellarValues.Color(tastingNotes.Red, tastingNotes.Green, tastingNotes.Blue);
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

        public string Color { get; }

        public string Source { get; }

        public string SourceName { get; }

        public string Language { get; }

        public LocationModel Location { get; }

        public ImageModel Image { get; }
    }
}
