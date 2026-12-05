using DistroFlow.Application.Common;
using DistroFlow.Application.DTOs.Payments;
using DistroFlow.Application.Errors;
using DistroFlow.Application.Interfaces.Persistence;
using DistroFlow.Application.Interfaces.Repositories;
using DistroFlow.Application.Interfaces.Services;
using DistroFlow.Domain.Entities;

namespace DistroFlow.Application.Services;

// A payment is one insert. The balance is summed when needed, so there is no running total
// for two payments to race on.
public class PaymentService : IPaymentService
{
    private readonly IPaymentRepository _paymentRepository;
    private readonly IRetailerRepository _retailerRepository;
    private readonly IUnitOfWork _unitOfWork;

    public PaymentService(
        IPaymentRepository paymentRepository,
        IRetailerRepository retailerRepository,
        IUnitOfWork unitOfWork)
    {
        _paymentRepository = paymentRepository;
        _retailerRepository = retailerRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<PagedResult<PaymentResponse>> ListAsync(
        PaymentListRequest request,
        CancellationToken cancellationToken = default)
    {
        var payments = await _paymentRepository.ListAsync(request.RetailerId, request.Page, request.PageSize, cancellationToken);
        return payments.Map(MapToResponse);
    }

    public async Task<Result<PaymentResponse>> RecordAsync(
        RecordPaymentRequest request,
        CancellationToken cancellationToken = default)
    {
        // Tenant-filtered, so another distributor's retailer is "not found".
        var retailer = await _retailerRepository.GetByIdReadOnlyAsync(request.RetailerId!.Value, cancellationToken);
        if (retailer is null)
            return PaymentErrors.RetailerNotFound;

        var payment = Payment.Record(
            retailer,
            request.Amount!.Value,
            request.ReceivedOn!.Value,
            string.IsNullOrWhiteSpace(request.Reference) ? null : request.Reference.Trim(),
            DateTime.UtcNow);

        _paymentRepository.Add(payment);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return MapToResponse(payment);
    }

    private static PaymentResponse MapToResponse(Payment payment) => new()
    {
        Id = payment.Id,
        RetailerId = payment.RetailerId,
        Amount = payment.Amount,
        ReceivedOn = payment.ReceivedOn,
        Reference = payment.Reference,
        RecordedAtUtc = payment.RecordedAtUtc
    };
}
