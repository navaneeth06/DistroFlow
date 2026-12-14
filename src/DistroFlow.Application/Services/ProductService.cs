using DistroFlow.Application.Common;
using DistroFlow.Application.DTOs.Common;
using DistroFlow.Application.DTOs.Products;
using DistroFlow.Application.Errors;
using DistroFlow.Application.Interfaces.Identity;
using DistroFlow.Application.Interfaces.Persistence;
using DistroFlow.Application.Interfaces.Repositories;
using DistroFlow.Application.Interfaces.Services;
using DistroFlow.Application.Interfaces.Storage;
using DistroFlow.Domain.Entities;

namespace DistroFlow.Application.Services;

public class ProductService : IProductService
{
    private readonly IProductRepository _productRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentTenant _currentTenant;
    private readonly IFileStorage _fileStorage;

    public ProductService(
        IProductRepository productRepository,
        IUnitOfWork unitOfWork,
        ICurrentTenant currentTenant,
        IFileStorage fileStorage)
    {
        _productRepository = productRepository;
        _unitOfWork = unitOfWork;
        _currentTenant = currentTenant;
        _fileStorage = fileStorage;
    }

    public async Task<PagedResult<ProductResponse>> ListAsync(
        CatalogueRequest request,
        CancellationToken cancellationToken = default)
    {
        var products = await _productRepository.ListAsync(
            request.ToFilter(), request.Page, request.PageSize, cancellationToken);
        return products.Map(MapToResponse);
    }

    public Task<CatalogueFacetsResponse> GetFacetsAsync(
        CatalogueRequest request,
        CancellationToken cancellationToken = default) =>
        _productRepository.GetFacetsAsync(request.ToFilter(), cancellationToken);

    public async Task<Result<ProductResponse>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var product = await _productRepository.GetByIdReadOnlyAsync(id, cancellationToken);
        if (product is null)
            return ProductErrors.NotFound;

        return MapToResponse(product);
    }

    public async Task<Result<ProductResponse>> CreateAsync(
        ProductRequest request,
        CancellationToken cancellationToken = default)
    {
        var product = new Product
        {
            TenantId = _currentTenant.RequireTenantId(),
            CreatedAtUtc = DateTime.UtcNow
        };
        Apply(request, product);
        _productRepository.Add(product);

        return await SaveAsync(product, cancellationToken);
    }

    public async Task<Result<ProductResponse>> UpdateAsync(
        Guid id,
        ProductRequest request,
        CancellationToken cancellationToken = default)
    {
        var product = await _productRepository.GetByIdAsync(id, cancellationToken);
        if (product is null)
            return ProductErrors.NotFound;

        Apply(request, product);
        product.UpdatedAtUtc = DateTime.UtcNow;

        return await SaveAsync(product, cancellationToken);
    }

    public async Task<Result<ProductResponse>> SetActiveAsync(
        Guid id,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        var product = await _productRepository.GetByIdAsync(id, cancellationToken);
        if (product is null)
            return ProductErrors.NotFound;

        if (isActive)
            product.Activate(DateTime.UtcNow);
        else
            product.Deactivate(DateTime.UtcNow);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return MapToResponse(product);
    }

    public async Task<Result<ProductResponse>> SetStockAsync(
        Guid id,
        SetStockRequest request,
        CancellationToken cancellationToken = default)
    {
        // Locked so an order can't reserve stock between the check and the save.
        await using var transaction = await _unitOfWork.BeginTransactionAsync(cancellationToken);
        await _productRepository.LockForUpdateAsync(_currentTenant.RequireTenantId(), id, cancellationToken);

        var product = await _productRepository.GetByIdAsync(id, cancellationToken);
        if (product is null)
            return ProductErrors.NotFound;

        var quantity = request.StockOnHand!.Value;
        if (quantity < product.StockReserved)
            return ProductErrors.StockBelowReserved(product.StockReserved);

        product.SetStockOnHand(quantity, DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return MapToResponse(product);
    }

    public async Task<Result<ProductResponse>> SetImageAsync(
        Guid id,
        byte[] content,
        CancellationToken cancellationToken = default)
    {
        var image = ImageFiles.Check(content);
        if (!image.IsSuccess)
            return image.Error!;

        var product = await _productRepository.GetByIdAsync(id, cancellationToken);
        if (product is null)
            return ProductErrors.NotFound;

        var oldKey = product.ImageKey;
        product.ImageKey = await _fileStorage.SaveAsync(content, image.Value, cancellationToken);
        product.UpdatedAtUtc = DateTime.UtcNow;
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // Delete only after the save, so the product never points at a missing file.
        if (oldKey is not null)
            await _fileStorage.DeleteAsync(oldKey, cancellationToken);

        return MapToResponse(product);
    }

    public async Task<Result<ProductResponse>> RemoveImageAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var product = await _productRepository.GetByIdAsync(id, cancellationToken);
        if (product is null)
            return ProductErrors.NotFound;

        var oldKey = product.ImageKey;
        if (oldKey is null)
            return MapToResponse(product);

        product.ImageKey = null;
        product.UpdatedAtUtc = DateTime.UtcNow;
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _fileStorage.DeleteAsync(oldKey, cancellationToken);

        return MapToResponse(product);
    }

    private static void Apply(ProductRequest request, Product product)
    {
        product.Sku = request.Sku.Trim().ToUpperInvariant();
        product.Name = request.Name.Trim();
        product.Description = request.Description.NullIfBlank();
        product.Unit = request.Unit;
        product.Brand = request.Brand.NullIfBlank();
        product.Category = request.Category.NullIfBlank();
    }

    private async Task<Result<ProductResponse>> SaveAsync(Product product, CancellationToken cancellationToken)
    {
        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (UniqueConstraintViolationException ex)
            when (ex.ConstraintName == ConstraintNames.ProductSkuPerTenant)
        {
            return ProductErrors.SkuInUse;
        }

        return MapToResponse(product);
    }

    private ProductResponse MapToResponse(Product product) => new()
    {
        Id = product.Id,
        Sku = product.Sku,
        Name = product.Name,
        Description = product.Description,
        Unit = product.Unit,
        Brand = product.Brand,
        Category = product.Category,
        ImageUrl = product.ImageKey is null ? null : _fileStorage.GetUrl(product.ImageKey),
        StockOnHand = product.StockOnHand,
        StockReserved = product.StockReserved,
        StockAvailable = product.StockAvailable,
        IsActive = product.IsActive,
        CreatedAtUtc = product.CreatedAtUtc,
        UpdatedAtUtc = product.UpdatedAtUtc
    };
}
