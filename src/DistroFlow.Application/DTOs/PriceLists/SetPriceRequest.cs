using System.ComponentModel.DataAnnotations;
using DistroFlow.Application.Validators;

namespace DistroFlow.Application.DTOs.PriceLists;

public class SetPriceRequest
{
    // Upper bound is the largest value numeric(18,2) can hold.
    [Range(typeof(decimal), "0.01", "9999999999999999.99", ParseLimitsInInvariantCulture = true)]
    [MaxTwoDecimalPlaces]
    public decimal Price { get; set; }
}
