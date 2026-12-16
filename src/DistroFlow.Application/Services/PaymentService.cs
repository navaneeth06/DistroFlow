using DistroFlow.Application.Common;
using DistroFlow.Application.DTOs.Payments;
using DistroFlow.Application.Errors;
using DistroFlow.Application.Interfaces.Identity;
using DistroFlow.Application.Interfaces.Persistence;
using DistroFlow.Application.Interfaces.Repositories;
using DistroFlow.Application.Interfaces.Services;
using DistroFlow.Domain.Entities;

namespace DistroFlow.Application.Services;

// The balance is summed when needed, never stored, so there is no running total to drift.
public class PaymentService : IPaymentService
{
    private readonly IPaymentRepository _paymentRepository;
    private readonly IRetailerRepository _retailerRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentTenant _currentTenant;

    public PaymentService(
        IPaymentRepository paymentRepository,
        IRetailerRepository retailerRepository,
        IUnitOfWork unitOfWork,
        ICurrentTenant currentTenant)
    {
        _paymentRepository = paymentRepository;
        _retailerRepository = retailerRepository;
        _unitOfWork = unitOfWork;
        _currentTenant = currentTenant;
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
        var tenantId = _currentTenant.RequireTenantId();

        // Payments and orders for the same retailer queue up here, so two at once can't both pass the check below.
        await using var transaction = await _unitOfWork.BeginTransactionAsync(cancellationToken);
        await _retailerRepository.LockForUpdateAsync(tenantId, request.RetailerId!.Value, cancellationToken);

        // Tenant-filtered, so another distributor's retailer is "not found".
        var retailer = await _retailerRepository.GetByIdReadOnlyAsync(request.RetailerId.Value, cancellationToken);
        if (retailer is null)
            return PaymentErrors.RetailerNotFound;

        var outstanding = (await _retailerRepository.GetBalanceAsync(retailer.Id, DateTime.UtcNow, cancellationToken)).Outstanding;
        if (request.Amount!.Value > outstanding)
            return PaymentErrors.MoreThanOutstanding(outstanding);

        var payment = Payment.Record(
            retailer,
            request.Amount!.Value,
            request.ReceivedOn!.Value,
            string.IsNullOrWhiteSpace(request.Reference) ? null : request.Reference.Trim(),
            DateTime.UtcNow);

        _paymentRepository.Add(payment);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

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
