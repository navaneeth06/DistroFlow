using DistroFlow.Domain.Constants;
using DistroFlow.Domain.Pricing;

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

    public bool IsValidAt(DateTime utcNow) => utcNow >= ValidFromUtc && utcNow < ValidToUtc;

    public SchemeBenefit CalculateBenefit(int quantity, decimal unitPrice)
    {
        if (Type == SchemeTypes.BuyXGetYFree)
        {
            // Integer division: buy 10 get 1 on 25 units gives 2 free.
            var freeQuantity = quantity / BuyQuantity!.Value * FreeQuantity!.Value;
            return new SchemeBenefit(Id, freeQuantity, 0m);
        }

        if (quantity < MinQuantity!.Value)
            return new SchemeBenefit(Id, 0, 0m);

        // Money is rounded to paise, half away from zero (0.005 -> 0.01), as on a printed bill.
        var discount = Math.Round(
            quantity * unitPrice * DiscountPercent!.Value / 100m, 2, MidpointRounding.AwayFromZero);

        return new SchemeBenefit(Id, 0, discount);
    }
}
