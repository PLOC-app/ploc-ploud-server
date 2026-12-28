namespace Ploc.Ploud.Api
{
    public sealed record LocationModel(double Latitude, double Longitude)
    {
        public static LocationModel From(double latitude, double longitude)
        {
            return latitude == 0 && longitude == 0 ? null : new LocationModel(latitude, longitude);
        }
    }
}
