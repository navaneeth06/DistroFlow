using DistroFlow.Application.Common;
using DistroFlow.Application.DTOs.Common;
using DistroFlow.Application.DTOs.Products;
using DistroFlow.Application.Errors;
using DistroFlow.Application.Interfaces.Identity;
using DistroFlow.Application.Interfaces.Persistence;
using DistroFlow.Application.Interfaces.Repositories;
using DistroFlow.Application.Interfaces.Services;
using DistroFlow.Domain.Entities;

namespace DistroFlow.Application.Services;

public class ProductService : IProductService
{
    private readonly IProductRepository _productRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentTenant _currentTenant;

    public ProductService(
        IProductRepository productRepository,
        IUnitOfWork unitOfWork,
        ICurrentTenant currentTenant)
    {
        _productRepository = productRepository;
        _unitOfWork = unitOfWork;
        _currentTenant = currentTenant;
    }

    public async Task<PagedResult<ProductResponse>> ListAsync(
        SearchPageRequest request,
        CancellationToken cancellationToken = default)
    {
        var products = await _productRepository.ListAsync(
            request.Search.NullIfBlank(), request.Page, request.PageSize, cancellationToken);
        return products.Map(MapToResponse);
    }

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

    private static ProductResponse MapToResponse(Product product) => new()
    {
        Id = product.Id,
        Sku = product.Sku,
        Name = product.Name,
        Description = product.Description,
        Unit = product.Unit,
        Brand = product.Brand,
        Category = product.Category,
        IsActive = product.IsActive,
        CreatedAtUtc = product.CreatedAtUtc,
        UpdatedAtUtc = product.UpdatedAtUtc
    };
}
