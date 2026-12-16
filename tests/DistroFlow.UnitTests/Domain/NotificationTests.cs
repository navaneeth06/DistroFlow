using DistroFlow.Domain.Entities;

namespace DistroFlow.UnitTests.Domain;

public class NotificationTests
{
    [Fact]
    public void A_new_notification_is_unread()
    {
        var notification = Notification.Create(Guid.NewGuid(), Guid.NewGuid(), "Order ORD-1 placed", "/orders/1", DateTime.UtcNow);

        Assert.False(notification.IsRead);
        Assert.Null(notification.ReadAtUtc);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Message_is_required(string message)
    {
        Assert.Throws<ArgumentException>(() =>
            Notification.Create(Guid.NewGuid(), Guid.NewGuid(), message, null, DateTime.UtcNow));
    }

    [Fact]
    public void Marking_read_twice_keeps_the_first_time()
    {
        var notification = Notification.Create(Guid.NewGuid(), Guid.NewGuid(), "Stock low", null, DateTime.UtcNow);
        var firstRead = new DateTime(2026, 12, 16, 10, 0, 0, DateTimeKind.Utc);

        notification.MarkRead(firstRead);
        notification.MarkRead(firstRead.AddHours(1));

        Assert.True(notification.IsRead);
        Assert.Equal(firstRead, notification.ReadAtUtc);
    }
}
