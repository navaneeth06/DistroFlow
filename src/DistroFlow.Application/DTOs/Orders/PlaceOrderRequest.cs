using System.ComponentModel.DataAnnotations;

namespace DistroFlow.Application.DTOs.Orders;

// Placed by an employee, for any retailer of the distributor.
public class PlaceOrderRequest : OrderLinesRequest
{
    [Required]
    public Guid? RetailerId { get; set; }
}

// Only products and quantities: every price is decided on the server.
public class OrderLinesRequest : IValidatableObject
{
    [Required]
    [Length(1, 100)]
    public List<PlaceOrderLineRequest> Lines { get; set; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Lines.GroupBy(l => l.ProductId).Any(g => g.Count() > 1))
            yield return new ValidationResult("Each product can appear only once.", [nameof(Lines)]);
    }
}

public class PlaceOrderLineRequest
{
    [Required]
    public Guid? ProductId { get; set; }

    [Range(1, 100_000)]
    public int Quantity { get; set; }
}
