using DistroFlow.Domain.Constants;

namespace DistroFlow.Domain.Entities;

// A time-limited promotion on one product. Only the fields of its type are set.
public class Scheme
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public Guid TenantId { get; set; }

    public string Name { get; set; } = string.Empty;

    public Guid ProductId { get; set; }

    public string Type { get; private set; } = string.Empty;

    public int? BuyQuantity { get; private set; }

    public int? FreeQuantity { get; private set; }

    public int? MinQuantity { get; private set; }

    public decimal? DiscountPercent { get; private set; }

    // Valid from ValidFromUtc (inclusive) up to ValidToUtc (exclusive).
    public DateTime ValidFromUtc { get; private set; }

    public DateTime ValidToUtc { get; private set; }

    public DateTime CreatedAtUtc { get; set; }

    public DateTime? UpdatedAtUtc { get; set; }

    public void SetBuyXGetYFree(int buyQuantity, int freeQuantity)
    {
        if (buyQuantity < 1)
            throw new ArgumentOutOfRangeException(nameof(buyQuantity), "Buy quantity must be at least 1.");

        if (freeQuantity < 1)
            throw new ArgumentOutOfRangeException(nameof(freeQuantity), "Free quantity must be at least 1.");

        Type = SchemeTypes.BuyXGetYFree;
        BuyQuantity = buyQuantity;
        FreeQuantity = freeQuantity;
        MinQuantity = null;
        DiscountPercent = null;
    }

    public void SetVolumeDiscount(int minQuantity, decimal discountPercent)
    {
        if (minQuantity < 1)
            throw new ArgumentOutOfRangeException(nameof(minQuantity), "Minimum quantity must be at least 1.");

        if (discountPercent is <= 0 or > 100 || decimal.Round(discountPercent, 2) != discountPercent)
            throw new ArgumentOutOfRangeException(
                nameof(discountPercent), "Discount must be above 0 and at most 100, with up to 2 decimal places.");

        Type = SchemeTypes.VolumeDiscount;
        MinQuantity = minQuantity;
        DiscountPercent = discountPercent;
        BuyQuantity = null;
        FreeQuantity = null;
    }

    public void SetValidity(DateTime validFromUtc, DateTime validToUtc)
    {
        if (validFromUtc.Kind != DateTimeKind.Utc || validToUtc.Kind != DateTimeKind.Utc)
            throw new ArgumentException("Validity dates must be UTC.");

        if (validToUtc <= validFromUtc)
            throw new ArgumentException("Validity end must be after its start.", nameof(validToUtc));

        ValidFromUtc = validFromUtc;
        ValidToUtc = validToUtc;
    }
}
