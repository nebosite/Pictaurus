namespace Pictaurus
{
    /// <summary>Where a photo was taken, in decimal degrees (south and west are negative).</summary>
    internal class GpsPosition
    {
        public GpsPosition(double latitude, double longitude)
        {
            Latitude = latitude;
            Longitude = longitude;
        }

        public double Latitude { get; private set; }
        public double Longitude { get; private set; }
    }
}
