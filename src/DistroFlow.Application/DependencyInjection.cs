using DistroFlow.Application.Interfaces.Services;
using DistroFlow.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace DistroFlow.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<ITenantService, TenantService>();
        services.AddScoped<IEmployeeService, EmployeeService>();
        services.AddScoped<IProductService, ProductService>();
        services.AddScoped<IPriceListService, PriceListService>();
        services.AddScoped<IRetailerService, RetailerService>();
        services.AddScoped<ISchemeService, SchemeService>();
        services.AddScoped<IOrderService, OrderService>();
        services.AddScoped<IInvoiceService, InvoiceService>();
        services.AddScoped<IPaymentService, PaymentService>();
        services.AddScoped<IReportService, ReportService>();
        services.AddScoped<IShopService, ShopService>();
        services.AddScoped<INotificationService, NotificationService>();

        return services;
    }
}
