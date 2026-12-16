namespace DistroFlow.Domain.Entities;

// One row per recipient, so each employee reads their own copy.
public class Notification
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public Guid TenantId { get; private set; }

    public Guid EmployeeId { get; private set; }

    public string Message { get; private set; } = string.Empty;

    // Page in the web app to open, e.g. /orders/{id}.
    public string? Link { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    public DateTime? ReadAtUtc { get; private set; }

    public bool IsRead => ReadAtUtc is not null;

    public static Notification Create(Guid tenantId, Guid employeeId, string message, string? link, DateTime utcNow)
    {
        if (string.IsNullOrWhiteSpace(message))
            throw new ArgumentException("A notification needs a message.", nameof(message));

        return new Notification
        {
            TenantId = tenantId,
            EmployeeId = employeeId,
            Message = message,
            Link = link,
            CreatedAtUtc = utcNow
        };
    }

    public void MarkRead(DateTime utcNow)
    {
        ReadAtUtc ??= utcNow;
    }
}
