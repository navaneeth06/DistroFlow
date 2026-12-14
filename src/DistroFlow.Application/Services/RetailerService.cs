using DistroFlow.Application.Common;
using DistroFlow.Application.DTOs.Common;
using DistroFlow.Application.DTOs.Retailers;
using DistroFlow.Application.Errors;
using DistroFlow.Application.Interfaces.Identity;
using DistroFlow.Application.Interfaces.Persistence;
using DistroFlow.Application.Interfaces.Repositories;
using DistroFlow.Application.Interfaces.Services;
using DistroFlow.Domain.Entities;
using Microsoft.Extensions.Options;

namespace DistroFlow.Application.Services;

public class RetailerService : IRetailerService
{
    private readonly IRetailerRepository _retailerRepository;
    private readonly IPriceListRepository _priceListRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentTenant _currentTenant;
    private readonly FrontendOptions _frontend;

    public RetailerService(
        IRetailerRepository retailerRepository,
        IPriceListRepository priceListRepository,
        IUnitOfWork unitOfWork,
        ICurrentTenant currentTenant,
        IOptions<FrontendOptions> frontendOptions)
    {
        _retailerRepository = retailerRepository;
        _priceListRepository = priceListRepository;
        _unitOfWork = unitOfWork;
        _currentTenant = currentTenant;
        _frontend = frontendOptions.Value;
    }

    public async Task<PagedResult<RetailerResponse>> ListAsync(
        SearchPageRequest request,
        CancellationToken cancellationToken = default)
    {
        var retailers = await _retailerRepository.ListAsync(
            request.Search.NullIfBlank(), request.Page, request.PageSize, cancellationToken);
        return retailers.Map(MapToResponse);
    }

    public async Task<Result<RetailerResponse>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var retailer = await _retailerRepository.GetByIdReadOnlyAsync(id, cancellationToken);
        if (retailer is null)
            return RetailerErrors.NotFound;

        return MapToResponse(retailer);
    }

    public async Task<Result<RetailerBalanceResponse>> GetBalanceAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var retailer = await _retailerRepository.GetByIdReadOnlyAsync(id, cancellationToken);
        if (retailer is null)
            return RetailerErrors.NotFound;

        var balance = await _retailerRepository.GetBalanceAsync(id, DateTime.UtcNow, cancellationToken);

        return new RetailerBalanceResponse
        {
            UnbilledOrders = balance.UnbilledOrders,
            Invoiced = balance.Invoiced,
            Paid = balance.Paid,
            Outstanding = balance.Outstanding,
            Overdue = balance.Overdue,
            CreditLimit = retailer.CreditLimit,
            AvailableCredit = retailer.CreditLimit - balance.Outstanding
        };
    }

    public async Task<Result<RetailerResponse>> CreateAsync(
        RetailerRequest request,
        CancellationToken cancellationToken = default)
    {
        // Tenant-filtered, so another distributor's price list is "not found".
        if (!await _priceListRepository.ExistsAsync(request.PriceListId!.Value, cancellationToken))
            return RetailerErrors.PriceListNotFound;

        var retailer = new Retailer
        {
            TenantId = _currentTenant.RequireTenantId(),
            CreatedAtUtc = DateTime.UtcNow
        };
        Apply(request, retailer);
        _retailerRepository.Add(retailer);

        return await SaveAsync(retailer, cancellationToken);
    }

    public async Task<Result<RetailerResponse>> UpdateAsync(
        Guid id,
        RetailerRequest request,
        CancellationToken cancellationToken = default)
    {
        var retailer = await _retailerRepository.GetByIdAsync(id, cancellationToken);
        if (retailer is null)
            return RetailerErrors.NotFound;

        if (!await _priceListRepository.ExistsAsync(request.PriceListId!.Value, cancellationToken))
            return RetailerErrors.PriceListNotFound;

        Apply(request, retailer);
        retailer.UpdatedAtUtc = DateTime.UtcNow;

        return await SaveAsync(retailer, cancellationToken);
    }

    public async Task<Result<RetailerResponse>> SetCreditLimitAsync(
        Guid id,
        CreditLimitRequest request,
        CancellationToken cancellationToken = default)
    {
        var retailer = await _retailerRepository.GetByIdAsync(id, cancellationToken);
        if (retailer is null)
            return RetailerErrors.NotFound;

        retailer.SetCreditLimit(request.CreditLimit!.Value, DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return MapToResponse(retailer);
    }

    public async Task<Result<OrderLinkResponse>> CreateOrderLinkAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var retailer = await _retailerRepository.GetByIdAsync(id, cancellationToken);
        if (retailer is null)
            return RetailerErrors.NotFound;

        var (token, hash) = OrderLinkTokens.Create();
        retailer.SetOrderLink(hash, DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new OrderLinkResponse
        {
            Url = $"{_frontend.BaseUrl.TrimEnd('/')}/order/{token}",
            CreatedAtUtc = retailer.OrderLinkCreatedAtUtc!.Value
        };
    }

    public async Task<Result> RevokeOrderLinkAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var retailer = await _retailerRepository.GetByIdAsync(id, cancellationToken);
        if (retailer is null)
            return RetailerErrors.NotFound;

        retailer.RevokeOrderLink(DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    private static void Apply(RetailerRequest request, Retailer retailer)
    {
        retailer.Code = request.Code.Trim().ToUpperInvariant();
        retailer.Name = request.Name.Trim();
        retailer.Phone = request.Phone.Trim();
        retailer.Email = request.Email.NullIfBlank();
        retailer.Address = request.Address.NullIfBlank();
        retailer.PriceListId = request.PriceListId!.Value;
        retailer.SetPaymentTerms(request.PaymentTermsDays);
    }

    private async Task<Result<RetailerResponse>> SaveAsync(Retailer retailer, CancellationToken cancellationToken)
    {
        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (UniqueConstraintViolationException ex)
            when (ex.ConstraintName == ConstraintNames.RetailerCodePerTenant)
        {
            return RetailerErrors.CodeInUse;
        }

        return MapToResponse(retailer);
    }

    private static RetailerResponse MapToResponse(Retailer retailer) => new()
    {
        Id = retailer.Id,
        Code = retailer.Code,
        Name = retailer.Name,
        Phone = retailer.Phone,
        Email = retailer.Email,
        Address = retailer.Address,
        PriceListId = retailer.PriceListId,
        CreditLimit = retailer.CreditLimit,
        PaymentTermsDays = retailer.PaymentTermsDays,
        HasOrderLink = retailer.OrderLinkTokenHash is not null,
        OrderLinkCreatedAtUtc = retailer.OrderLinkCreatedAtUtc,
        CreatedAtUtc = retailer.CreatedAtUtc,
        UpdatedAtUtc = retailer.UpdatedAtUtc
    };
}
