namespace Ploc.Ploud.Api
{
    public sealed record TastingNotesSheetModel(
        float? Decanting,
        float? ServiceTemperature,
        string WhiskyType,
        TastingNotesVisualModel Visual,
        TastingNotesNoseModel Nose,
        TastingNotesMouthModel Mouth);
}
