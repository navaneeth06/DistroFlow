namespace DistroFlow.Application.Common;

// Dates are stored in UTC, but a distributor's "day" starts at midnight in its own time zone.
public static class LocalDays
{
    // Midnight at the start of the day in the time zone, as a UTC instant.
    public static DateTime StartUtc(DateOnly day, string timeZoneId) =>
        TimeZoneInfo.ConvertTimeToUtc(day.ToDateTime(TimeOnly.MinValue), TimeZoneInfo.FindSystemTimeZoneById(timeZoneId));
}
