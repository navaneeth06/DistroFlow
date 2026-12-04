namespace DistroFlow.Domain.Entities;

public class Product
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public Guid TenantId { get; set; }

    // Stored upper-case, unique per distributor.
    public string Sku { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string Unit { get; set; } = string.Empty;

    public string? Brand { get; set; }

    public string? Category { get; set; }

    public string? ImageKey { get; set; }

    // Inactive products stay in history but can't be ordered.
    public bool IsActive { get; private set; } = true;

    public DateTime CreatedAtUtc { get; set; }

    public DateTime? UpdatedAtUtc { get; set; }

    public void Activate(DateTime utcNow)
    {
        if (IsActive)
            return;

        IsActive = true;
        UpdatedAtUtc = utcNow;
    }

    public void Deactivate(DateTime utcNow)
    {
        if (!IsActive)
            return;

        IsActive = false;
        UpdatedAtUtc = utcNow;
    }
}
