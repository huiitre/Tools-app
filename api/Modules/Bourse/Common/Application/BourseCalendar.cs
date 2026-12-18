namespace Tools.Api.Modules.Bourse.Common.Application;

public static class BourseCalendar
{
    private static readonly TimeZoneInfo Paris = TimeZoneInfo.FindSystemTimeZoneById("Europe/Paris");

    // Date du jour à Paris : celle des cours d'Euronext et des relevés des courtiers français.
    public static DateOnly Today() => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Paris));
}
