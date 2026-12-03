using DistroFlow.Domain.Entities;

namespace DistroFlow.Domain.Pricing;

public static class SchemeCalculator
{
    // Schemes don't stack: of those valid now, the one worth the most to the retailer wins.
    public static SchemeBenefit BestBenefit(
        IEnumerable<Scheme> schemes,
        Guid productId,
        int quantity,
        decimal unitPrice,
        DateTime utcNow)
    {
        if (quantity < 1)
            throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be at least 1.");

        if (unitPrice <= 0)
            throw new ArgumentOutOfRangeException(nameof(unitPrice), "Unit price must be greater than zero.");

        var best = schemes
            .Where(s => s.ProductId == productId && s.IsValidAt(utcNow))
            .OrderBy(s => s.Id) // same answer every time when two schemes tie
            .Select(s => s.CalculateBenefit(quantity, unitPrice))
            .MaxBy(b => b.ValueAt(unitPrice));

        return best is null || best.ValueAt(unitPrice) == 0 ? SchemeBenefit.None : best;
    }
}
