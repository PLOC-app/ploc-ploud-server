namespace Ploc.Ploud.Api
{
    public sealed record TastingNotesColorModel(int R, int G, int B, string Hex)
    {
        public static TastingNotesColorModel From(int red, int green, int blue)
        {
            string hex = red == 0 && green == 0 && blue == 0 ? null : CellarValues.Color(red, green, blue);

            return hex == null ? null : new TastingNotesColorModel(red, green, blue, hex);
        }
    }
}
