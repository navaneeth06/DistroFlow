using DistroFlow.Application.Common;
using DistroFlow.Application.DTOs.Common;
using DistroFlow.Application.DTOs.Schemes;
using DistroFlow.Application.Errors;
using DistroFlow.Application.Interfaces.Identity;
using DistroFlow.Application.Interfaces.Persistence;
using DistroFlow.Application.Interfaces.Repositories;
using DistroFlow.Application.Interfaces.Services;
using DistroFlow.Domain.Constants;
using DistroFlow.Domain.Entities;

namespace DistroFlow.Application.Services;

public class SchemeService : ISchemeService
{
    private readonly ISchemeRepository _schemeRepository;
    private readonly IProductRepository _productRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentTenant _currentTenant;

    public SchemeService(
        ISchemeRepository schemeRepository,
        IProductRepository productRepository,
        IUnitOfWork unitOfWork,
        ICurrentTenant currentTenant)
    {
        _schemeRepository = schemeRepository;
        _productRepository = productRepository;
        _unitOfWork = unitOfWork;
        _currentTenant = currentTenant;
    }

    public async Task<PagedResult<SchemeResponse>> ListAsync(
        PageRequest request,
        CancellationToken cancellationToken = default)
    {
        var schemes = await _schemeRepository.ListAsync(request.Page, request.PageSize, cancellationToken);
        return schemes.Map(MapToResponse);
    }

    public async Task<Result<SchemeResponse>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var scheme = await _schemeRepository.GetByIdReadOnlyAsync(id, cancellationToken);
        if (scheme is null)
            return SchemeErrors.NotFound;

        return MapToResponse(scheme);
    }

    public async Task<Result<SchemeResponse>> CreateAsync(
        SchemeRequest request,
        CancellationToken cancellationToken = default)
    {
        // Tenant-filtered, so another distributor's product is "not found".
        if (await _productRepository.GetByIdReadOnlyAsync(request.ProductId!.Value, cancellationToken) is null)
            return SchemeErrors.ProductNotFound;

        var scheme = new Scheme
        {
            TenantId = _currentTenant.RequireTenantId(),
            CreatedAtUtc = DateTime.UtcNow
        };
        Apply(request, scheme);
        _schemeRepository.Add(scheme);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return MapToResponse(scheme);
    }

    public async Task<Result<SchemeResponse>> UpdateAsync(
        Guid id,
        SchemeRequest request,
        CancellationToken cancellationToken = default)
    {
        var scheme = await _schemeRepository.GetByIdAsync(id, cancellationToken);
        if (scheme is null)
            return SchemeErrors.NotFound;

        if (await _productRepository.GetByIdReadOnlyAsync(request.ProductId!.Value, cancellationToken) is null)
            return SchemeErrors.ProductNotFound;

        Apply(request, scheme);
        scheme.UpdatedAtUtc = DateTime.UtcNow;

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return MapToResponse(scheme);
    }

    // The request was validated, so the fields of the chosen type are present.
    private static void Apply(SchemeRequest request, Scheme scheme)
    {
        scheme.Name = request.Name.Trim();
        scheme.ProductId = request.ProductId!.Value;

        if (request.Type == SchemeTypes.BuyXGetYFree)
            scheme.SetBuyXGetYFree(request.BuyQuantity!.Value, request.FreeQuantity!.Value);
        else
            scheme.SetVolumeDiscount(request.MinQuantity!.Value, request.DiscountPercent!.Value);

        scheme.SetValidity(request.ValidFrom!.Value.UtcDateTime, request.ValidTo!.Value.UtcDateTime);
    }

    private static SchemeResponse MapToResponse(Scheme scheme) => new()
    {
        Id = scheme.Id,
        Name = scheme.Name,
        ProductId = scheme.ProductId,
        Type = scheme.Type,
        BuyQuantity = scheme.BuyQuantity,
        FreeQuantity = scheme.FreeQuantity,
        MinQuantity = scheme.MinQuantity,
        DiscountPercent = scheme.DiscountPercent,
        ValidFromUtc = scheme.ValidFromUtc,
        ValidToUtc = scheme.ValidToUtc,
        CreatedAtUtc = scheme.CreatedAtUtc,
        UpdatedAtUtc = scheme.UpdatedAtUtc
    };
}
