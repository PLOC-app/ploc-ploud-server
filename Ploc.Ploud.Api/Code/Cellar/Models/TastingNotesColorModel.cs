namespace Ploc.Ploud.Api
{
    public sealed record TastingNotesColorModel(int? R, int? G, int? B, string Hex, string OcValue)
    {
        public static TastingNotesColorModel From(int red, int green, int blue, int family)
        {
            string hex = red == 0 && green == 0 && blue == 0 ? null : CellarValues.Color(red, green, blue);
            string ocValue = CellarEnums.ColorFamily(family);

            if (hex == null)
            {
                return ocValue == null ? null : new TastingNotesColorModel(null, null, null, null, ocValue);
            }

            return new TastingNotesColorModel(red, green, blue, hex, ocValue);
        }
    }
}
