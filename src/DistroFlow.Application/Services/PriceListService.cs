using DistroFlow.Application.Common;
using DistroFlow.Application.DTOs.Common;
using DistroFlow.Application.DTOs.PriceLists;
using DistroFlow.Application.Errors;
using DistroFlow.Application.Interfaces.Identity;
using DistroFlow.Application.Interfaces.Persistence;
using DistroFlow.Application.Interfaces.Repositories;
using DistroFlow.Application.Interfaces.Services;
using DistroFlow.Domain.Entities;

namespace DistroFlow.Application.Services;

public class PriceListService : IPriceListService
{
    private readonly IPriceListRepository _priceListRepository;
    private readonly IProductRepository _productRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentTenant _currentTenant;

    public PriceListService(
        IPriceListRepository priceListRepository,
        IProductRepository productRepository,
        IUnitOfWork unitOfWork,
        ICurrentTenant currentTenant)
    {
        _priceListRepository = priceListRepository;
        _productRepository = productRepository;
        _unitOfWork = unitOfWork;
        _currentTenant = currentTenant;
    }

    public async Task<PagedResult<PriceListResponse>> ListAsync(
        PageRequest request,
        CancellationToken cancellationToken = default)
    {
        var priceLists = await _priceListRepository.ListAsync(request.Page, request.PageSize, cancellationToken);
        return priceLists.Map(MapToResponse);
    }

    public async Task<Result<PriceListDetailsResponse>> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var priceList = await _priceListRepository.GetDetailsAsync(id, cancellationToken);
        if (priceList is null)
            return PriceListErrors.NotFound;

        return new PriceListDetailsResponse
        {
            Id = priceList.Id,
            Name = priceList.Name,
            CreatedAtUtc = priceList.CreatedAtUtc,
            UpdatedAtUtc = priceList.UpdatedAtUtc,
            Items = priceList.Items
                .OrderBy(i => i.Product.Name)
                .Select(i => MapToResponse(i, i.Product))
                .ToList()
        };
    }

    public async Task<Result<PriceListResponse>> CreateAsync(
        PriceListRequest request,
        CancellationToken cancellationToken = default)
    {
        var priceList = new PriceList
        {
            TenantId = _currentTenant.RequireTenantId(),
            Name = request.Name.Trim(),
            CreatedAtUtc = DateTime.UtcNow
        };
        _priceListRepository.Add(priceList);

        return await SaveAsync(priceList, cancellationToken);
    }

    public async Task<Result<PriceListResponse>> RenameAsync(
        Guid id,
        PriceListRequest request,
        CancellationToken cancellationToken = default)
    {
        var priceList = await _priceListRepository.GetByIdAsync(id, cancellationToken);
        if (priceList is null)
            return PriceListErrors.NotFound;

        priceList.Name = request.Name.Trim();
        priceList.UpdatedAtUtc = DateTime.UtcNow;

        return await SaveAsync(priceList, cancellationToken);
    }

    public async Task<Result<PriceListItemResponse>> SetPriceAsync(
        Guid id,
        Guid productId,
        SetPriceRequest request,
        CancellationToken cancellationToken = default)
    {
        var priceList = await _priceListRepository.GetByIdAsync(id, cancellationToken);
        if (priceList is null)
            return PriceListErrors.NotFound;

        // Tenant-filtered, so another distributor's product is "not found".
        var product = await _productRepository.GetByIdReadOnlyAsync(productId, cancellationToken);
        if (product is null)
            return ProductErrors.NotFound;

        var item = priceList.SetPrice(product.Id, request.Price, DateTime.UtcNow);

        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (UniqueConstraintViolationException ex)
            when (ex.ConstraintName == ConstraintNames.PriceListItemPerProduct)
        {
            return PriceListErrors.PriceChangedConcurrently;
        }

        return MapToResponse(item, product);
    }

    public async Task<Result> RemovePriceAsync(
        Guid id,
        Guid productId,
        CancellationToken cancellationToken = default)
    {
        var priceList = await _priceListRepository.GetByIdAsync(id, cancellationToken);
        if (priceList is null)
            return PriceListErrors.NotFound;

        priceList.RemovePrice(productId, DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    private async Task<Result<PriceListResponse>> SaveAsync(PriceList priceList, CancellationToken cancellationToken)
    {
        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (UniqueConstraintViolationException ex)
            when (ex.ConstraintName == ConstraintNames.PriceListNamePerTenant)
        {
            return PriceListErrors.NameInUse;
        }

        return MapToResponse(priceList);
    }

    private static PriceListResponse MapToResponse(PriceList priceList) => new()
    {
        Id = priceList.Id,
        Name = priceList.Name,
        CreatedAtUtc = priceList.CreatedAtUtc,
        UpdatedAtUtc = priceList.UpdatedAtUtc
    };

    private static PriceListItemResponse MapToResponse(PriceListItem item, Product product) => new()
    {
        ProductId = product.Id,
        Sku = product.Sku,
        ProductName = product.Name,
        Unit = product.Unit,
        Price = item.Price
    };
}
