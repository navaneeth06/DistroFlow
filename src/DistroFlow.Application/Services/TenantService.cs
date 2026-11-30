using DistroFlow.Application.Common;
using DistroFlow.Application.DTOs.Tenants;
using DistroFlow.Application.Interfaces.Identity;
using DistroFlow.Application.Interfaces.Persistence;
using DistroFlow.Application.Interfaces.Repositories;
using DistroFlow.Application.Interfaces.Services;
using DistroFlow.Domain.Entities;

namespace DistroFlow.Application.Services;

public class TenantService : ITenantService
{
    private readonly ITenantRepository _tenantRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentTenant _currentTenant;

    public TenantService(
        ITenantRepository tenantRepository,
        IUnitOfWork unitOfWork,
        ICurrentTenant currentTenant)
    {
        _tenantRepository = tenantRepository;
        _unitOfWork = unitOfWork;
        _currentTenant = currentTenant;
    }

    public async Task<TenantResponse?> GetCurrentAsync(
        CancellationToken cancellationToken = default)
    {
        var tenant = await _tenantRepository.GetByIdReadOnlyAsync(
            _currentTenant.RequireTenantId(), cancellationToken);

        return tenant is null ? null : MapToResponse(tenant);
    }

    public async Task<TenantResponse?> UpdateCurrentAsync(
        UpdateTenantRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenant = await _tenantRepository.GetByIdAsync(
            _currentTenant.RequireTenantId(), cancellationToken);

        if (tenant is null)
            return null;

        tenant.Name = request.Name.Trim();
        tenant.Email = request.Email.NullIfBlank();
        tenant.Phone = request.Phone.NullIfBlank();
        tenant.CurrencyCode = request.CurrencyCode.Trim().ToUpperInvariant();
        tenant.InvoicePrefix = request.InvoicePrefix.Trim().ToUpperInvariant();
        tenant.FiscalYearStartMonth = request.FiscalYearStartMonth;
        tenant.TimeZoneId = request.TimeZoneId.Trim();
        tenant.UpdatedAtUtc = DateTime.UtcNow;

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return MapToResponse(tenant);
    }

    private static TenantResponse MapToResponse(Tenant tenant)
    {
        return new TenantResponse
        {
            Id = tenant.Id,
            Name = tenant.Name,
            Email = tenant.Email,
            Phone = tenant.Phone,
            CurrencyCode = tenant.CurrencyCode,
            InvoicePrefix = tenant.InvoicePrefix,
            FiscalYearStartMonth = tenant.FiscalYearStartMonth,
            TimeZoneId = tenant.TimeZoneId,
            IsActive = tenant.IsActive,
            CreatedAtUtc = tenant.CreatedAtUtc,
            UpdatedAtUtc = tenant.UpdatedAtUtc
        };
    }
}
