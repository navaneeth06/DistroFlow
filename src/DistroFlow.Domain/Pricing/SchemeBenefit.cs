namespace DistroFlow.Domain.Pricing;

// What a scheme gives on one order line: free units or a money discount, never both.
public sealed record SchemeBenefit(Guid? SchemeId, int FreeQuantity, decimal DiscountAmount)
{
    public static readonly SchemeBenefit None = new(null, 0, 0m);

    // Free units are valued at the line's unit price so the two kinds can be compared.
    public decimal ValueAt(decimal unitPrice) => FreeQuantity * unitPrice + DiscountAmount;
}
