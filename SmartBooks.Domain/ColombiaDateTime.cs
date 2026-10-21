namespace SmartBooks.Domain;

public static class ColombiaDateTime
{
    public static DateTime Now
    {
        get
        {
            var utc = DateTime.UtcNow;
            try
            {
                var tz = TimeZoneInfo.FindSystemTimeZoneById("America/Bogota");
                return TimeZoneInfo.ConvertTimeFromUtc(utc, tz);
            }
            catch (TimeZoneNotFoundException)
            {
                var tz = TimeZoneInfo.FindSystemTimeZoneById("SA Pacific Standard Time");
                return TimeZoneInfo.ConvertTimeFromUtc(utc, tz);
            }
        }
    }
}