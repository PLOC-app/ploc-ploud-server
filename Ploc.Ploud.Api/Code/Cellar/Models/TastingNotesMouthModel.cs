namespace Ploc.Ploud.Api
{
    public sealed record TastingNotesMouthModel(
        string Attack,
        string Sugar,
        string Alcohol,
        string Acidity,
        string Tannins,
        string Saltiness,
        string Persistence,
        float? Caudalies);
}
