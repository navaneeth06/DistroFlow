using DistroFlow.Application.Common;
using DistroFlow.Application.DTOs.Tenants;
using DistroFlow.Application.Errors;
using DistroFlow.Application.Interfaces.Identity;
using DistroFlow.Application.Interfaces.Persistence;
using DistroFlow.Application.Interfaces.Repositories;
using DistroFlow.Application.Interfaces.Services;
using DistroFlow.Application.Interfaces.Storage;
using DistroFlow.Domain.Entities;

namespace DistroFlow.Application.Services;

public class TenantService : ITenantService
{
    private readonly ITenantRepository _tenantRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentTenant _currentTenant;
    private readonly IFileStorage _fileStorage;

    public TenantService(
        ITenantRepository tenantRepository,
        IUnitOfWork unitOfWork,
        ICurrentTenant currentTenant,
        IFileStorage fileStorage)
    {
        _tenantRepository = tenantRepository;
        _unitOfWork = unitOfWork;
        _currentTenant = currentTenant;
        _fileStorage = fileStorage;
    }

    public async Task<Result<TenantResponse>> GetCurrentAsync(CancellationToken cancellationToken = default)
    {
        var tenant = await _tenantRepository.GetByIdReadOnlyAsync(_currentTenant.RequireTenantId(), cancellationToken);
        if (tenant is null)
            return TenantErrors.NotFound;

        return MapToResponse(tenant);
    }

    public async Task<Result<TenantResponse>> UpdateCurrentAsync(
        UpdateTenantRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenant = await _tenantRepository.GetByIdAsync(_currentTenant.RequireTenantId(), cancellationToken);
        if (tenant is null)
            return TenantErrors.NotFound;

        tenant.Name = request.Name.Trim();
        tenant.Email = request.Email.Trim();
        tenant.Phone = request.Phone.NullIfBlank();
        tenant.AddressLine = request.AddressLine.Trim();
        tenant.City = request.City.Trim();
        tenant.State = request.State;
        tenant.PinCode = request.PinCode;
        tenant.InvoicePrefix = request.InvoicePrefix.Trim().ToUpperInvariant();
        tenant.TimeZoneId = request.TimeZoneId.Trim();
        tenant.UpdatedAtUtc = DateTime.UtcNow;

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return MapToResponse(tenant);
    }

    public async Task<Result<TenantResponse>> SetLogoAsync(byte[] content, CancellationToken cancellationToken = default)
    {
        var image = ImageFiles.Check(content);
        if (!image.IsSuccess)
            return image.Error!;

        var tenant = await _tenantRepository.GetByIdAsync(_currentTenant.RequireTenantId(), cancellationToken);
        if (tenant is null)
            return TenantErrors.NotFound;

        var oldKey = tenant.LogoKey;
        tenant.LogoKey = await _fileStorage.SaveAsync(content, image.Value, cancellationToken);
        tenant.UpdatedAtUtc = DateTime.UtcNow;
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // Delete only after the save, so the tenant never points at a missing file.
        if (oldKey is not null)
            await _fileStorage.DeleteAsync(oldKey, cancellationToken);

        return MapToResponse(tenant);
    }

    public async Task<Result<TenantResponse>> RemoveLogoAsync(CancellationToken cancellationToken = default)
    {
        var tenant = await _tenantRepository.GetByIdAsync(_currentTenant.RequireTenantId(), cancellationToken);
        if (tenant is null)
            return TenantErrors.NotFound;

        var oldKey = tenant.LogoKey;
        if (oldKey is null)
            return MapToResponse(tenant);

        tenant.LogoKey = null;
        tenant.UpdatedAtUtc = DateTime.UtcNow;
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _fileStorage.DeleteAsync(oldKey, cancellationToken);

        return MapToResponse(tenant);
    }

    private TenantResponse MapToResponse(Tenant tenant) => new()
    {
        Id = tenant.Id,
        Name = tenant.Name,
        Email = tenant.Email,
        Phone = tenant.Phone,
        AddressLine = tenant.AddressLine,
        City = tenant.City,
        State = tenant.State,
        PinCode = tenant.PinCode,
        InvoicePrefix = tenant.InvoicePrefix,
        TimeZoneId = tenant.TimeZoneId,
        LogoUrl = tenant.LogoKey is null ? null : _fileStorage.GetUrl(tenant.LogoKey),
        IsActive = tenant.IsActive,
        CreatedAtUtc = tenant.CreatedAtUtc,
        UpdatedAtUtc = tenant.UpdatedAtUtc
    };
}
