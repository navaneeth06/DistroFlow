using DistroFlow.Application.Common;

namespace DistroFlow.UnitTests.Common;

public class LocalDaysTests
{
    [Fact]
    public void A_day_in_india_starts_at_18_30_utc_the_evening_before()
    {
        var start = LocalDays.StartUtc(new DateOnly(2026, 12, 5), "Asia/Kolkata");

        Assert.Equal(new DateTime(2026, 12, 4, 18, 30, 0, DateTimeKind.Utc), start);
        Assert.Equal(DateTimeKind.Utc, start.Kind);
    }

    [Fact]
    public void A_day_in_utc_starts_at_midnight_utc()
    {
        Assert.Equal(new DateTime(2026, 12, 5, 0, 0, 0, DateTimeKind.Utc), LocalDays.StartUtc(new DateOnly(2026, 12, 5), "UTC"));
    }
}
