using DistroFlow.Application.Interfaces.Identity;
using DistroFlow.Domain.Entities;
using DistroFlow.Infrastructure.Identity;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace DistroFlow.Infrastructure.Persistence;

public class AppDbContext : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>, IDataProtectionKeyContext
{
    public DbSet<Tenant> Tenants => Set<Tenant>();

    public DbSet<Employee> Employees => Set<Employee>();

    public DbSet<Product> Products => Set<Product>();

    public DbSet<PriceList> PriceLists => Set<PriceList>();

    public DbSet<PriceListItem> PriceListItems => Set<PriceListItem>();

    public DbSet<Retailer> Retailers => Set<Retailer>();

    public DbSet<Scheme> Schemes => Set<Scheme>();

    public DbSet<Order> Orders => Set<Order>();

    public DbSet<OrderLine> OrderLines => Set<OrderLine>();

    public DbSet<Invoice> Invoices => Set<Invoice>();

    public DbSet<Payment> Payments => Set<Payment>();

    public DbSet<Notification> Notifications => Set<Notification>();

    // ASP.NET Data Protection key ring, shared by every instance of the API.
    // The framework's own table: its int id is the one exception to "GUID ids everywhere".
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    private readonly ICurrentTenant _currentTenant;

    public AppDbContext(DbContextOptions<AppDbContext> options, ICurrentTenant currentTenant)
        : base(options)
    {
        _currentTenant = currentTenant;
    }

    // A context member (not a local) so EF reads it on every query.
    // Null for anonymous requests, so filtered queries return nothing.
    private Guid? CurrentTenantId => _currentTenant.TenantId;

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Trigram indexes make "contains" searches (ILIKE '%rice%') fast.
        builder.HasPostgresExtension("pg_trgm");

        builder.ApplyConfigurationsFromAssembly(
            typeof(AppDbContext).Assembly);

        // ApplicationUser is deliberately not filtered: login searches across tenants.
        builder.Entity<Employee>()
            .HasQueryFilter(e => e.TenantId == CurrentTenantId);

        builder.Entity<Product>()
            .HasQueryFilter(p => p.TenantId == CurrentTenantId);

        builder.Entity<PriceList>()
            .HasQueryFilter(p => p.TenantId == CurrentTenantId);

        builder.Entity<PriceListItem>()
            .HasQueryFilter(i => i.TenantId == CurrentTenantId);

        builder.Entity<Retailer>()
            .HasQueryFilter(r => r.TenantId == CurrentTenantId);

        builder.Entity<Scheme>()
            .HasQueryFilter(s => s.TenantId == CurrentTenantId);

        builder.Entity<Order>()
            .HasQueryFilter(o => o.TenantId == CurrentTenantId);

        builder.Entity<OrderLine>()
            .HasQueryFilter(l => l.TenantId == CurrentTenantId);

        builder.Entity<Invoice>()
            .HasQueryFilter(i => i.TenantId == CurrentTenantId);

        builder.Entity<Payment>()
            .HasQueryFilter(p => p.TenantId == CurrentTenantId);

        builder.Entity<Notification>()
            .HasQueryFilter(n => n.TenantId == CurrentTenantId);
    }
}
