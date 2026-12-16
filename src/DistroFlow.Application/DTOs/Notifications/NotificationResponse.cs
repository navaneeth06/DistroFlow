namespace DistroFlow.Application.DTOs.Notifications;

public class NotificationResponse
{
    public Guid Id { get; set; }

    public string Message { get; set; } = string.Empty;

    public string? Link { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public bool IsRead { get; set; }
}
