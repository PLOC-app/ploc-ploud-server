namespace Ploc.Ploud.Api
{
    public sealed record ImageModel(string Id, int? Width, int? Height)
    {
        public static ImageModel From(string identifier, int width, int height)
        {
            return string.IsNullOrEmpty(identifier) ? null : new ImageModel(identifier, CellarValues.Number(width), CellarValues.Number(height));
        }
    }
}
