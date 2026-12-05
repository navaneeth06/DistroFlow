namespace DistroFlow.Application.DTOs.Payments;

public class PaymentResponse
{
    public Guid Id { get; set; }

    public Guid RetailerId { get; set; }

    public decimal Amount { get; set; }

    public DateOnly ReceivedOn { get; set; }

    public string? Reference { get; set; }

    public DateTime RecordedAtUtc { get; set; }
}
