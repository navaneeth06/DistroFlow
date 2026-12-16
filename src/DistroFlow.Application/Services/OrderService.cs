using System.Globalization;
using DistroFlow.Application.Common;
using DistroFlow.Application.DTOs.Common;
using DistroFlow.Application.DTOs.Orders;
using DistroFlow.Application.Errors;
using DistroFlow.Application.Interfaces.Identity;
using DistroFlow.Application.Interfaces.Persistence;
using DistroFlow.Application.Interfaces.Repositories;
using DistroFlow.Application.Interfaces.Services;
using DistroFlow.Domain.Constants;
using DistroFlow.Domain.Entities;
using DistroFlow.Domain.Pricing;

namespace DistroFlow.Application.Services;

public class OrderService : IOrderService
{
    private static readonly CultureInfo IndianFormat = CultureInfo.GetCultureInfo("en-IN");

    private readonly IOrderRepository _orderRepository;
    private readonly IInvoiceRepository _invoiceRepository;
    private readonly IRetailerRepository _retailerRepository;
    private readonly IProductRepository _productRepository;
    private readonly IPriceListRepository _priceListRepository;
    private readonly ISchemeRepository _schemeRepository;
    private readonly ITenantRepository _tenantRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentTenant _currentTenant;
    private readonly INotificationService _notificationService;

    public OrderService(
        IOrderRepository orderRepository,
        IInvoiceRepository invoiceRepository,
        IRetailerRepository retailerRepository,
        IProductRepository productRepository,
        IPriceListRepository priceListRepository,
        ISchemeRepository schemeRepository,
        ITenantRepository tenantRepository,
        IUnitOfWork unitOfWork,
        ICurrentTenant currentTenant,
        INotificationService notificationService)
    {
        _orderRepository = orderRepository;
        _invoiceRepository = invoiceRepository;
        _retailerRepository = retailerRepository;
        _productRepository = productRepository;
        _priceListRepository = priceListRepository;
        _schemeRepository = schemeRepository;
        _tenantRepository = tenantRepository;
        _unitOfWork = unitOfWork;
        _currentTenant = currentTenant;
        _notificationService = notificationService;
    }

    public async Task<PagedResult<OrderResponse>> ListAsync(
        PageRequest request,
        CancellationToken cancellationToken = default)
    {
        var orders = await _orderRepository.ListAsync(request.Page, request.PageSize, cancellationToken);
        return orders.Map(MapToResponse);
    }

    public async Task<Result<OrderDetailsResponse>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var order = await _orderRepository.GetByIdReadOnlyAsync(id, cancellationToken);
        if (order is null)
            return OrderErrors.NotFound;

        return MapToDetails(order);
    }

    public async Task<Result<OrderDetailsResponse>> MoveAsync(
        Guid id,
        OrderStatus next,
        CancellationToken cancellationToken = default)
    {
        var order = await _orderRepository.GetByIdAsync(id, cancellationToken);
        if (order is null)
            return OrderErrors.NotFound;

        if (!order.CanMoveTo(next))
            return OrderErrors.CannotMove(order.Status, next);

        await using var transaction = await _unitOfWork.BeginTransactionAsync(cancellationToken);
        order.MoveTo(next);

        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            return OrderErrors.ChangedByAnotherUser;
        }

        // Only the request that won the save above gets here, so stock moves once per order.
        // Same sorted order as placing, so these row locks can't deadlock with a new order.
        foreach (var line in order.Lines.OrderBy(l => l.ProductId))
        {
            var units = line.Quantity + line.FreeQuantity;

            if (next == OrderStatus.Cancelled)
                await _productRepository.ReleaseStockAsync(line.ProductId, units, cancellationToken);
            else if (next == OrderStatus.Dispatched)
                await _productRepository.DeductStockAsync(line.ProductId, units, cancellationToken);
        }

        if (next == OrderStatus.Dispatched)
            await IssueInvoiceAsync(order, cancellationToken);

        await NotifyMovedAsync(order, next, cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return MapToDetails(order);
    }

    public async Task<Result<OrderDetailsResponse>> PlaceAsync(
        Guid retailerId,
        IReadOnlyList<PlaceOrderLineRequest> lines,
        CancellationToken cancellationToken = default)
    {
        var tenantId = _currentTenant.RequireTenantId();

        // Orders for the same retailer queue up here, so two at once can't both pass the credit check.
        await using var transaction = await _unitOfWork.BeginTransactionAsync(cancellationToken);
        await _retailerRepository.LockForUpdateAsync(tenantId, retailerId, cancellationToken);

        // All lookups are tenant-filtered, so another distributor's retailer or product is "not found".
        var retailer = await _retailerRepository.GetByIdReadOnlyAsync(retailerId, cancellationToken);
        if (retailer is null)
            return OrderErrors.RetailerNotFound;

        var now = DateTime.UtcNow;
        var productIds = lines.Select(l => l.ProductId!.Value).ToList();

        var products = (await _productRepository.GetByIdsReadOnlyAsync(productIds, cancellationToken))
            .ToDictionary(p => p.Id);
        var prices = await _priceListRepository.GetPricesAsync(retailer.PriceListId, productIds, cancellationToken);
        var schemes = await _schemeRepository.ListValidForProductsAsync(productIds, now, cancellationToken);

        var order = new Order
        {
            TenantId = tenantId,
            RetailerId = retailer.Id,
            PlacedAtUtc = now
        };

        for (var i = 0; i < lines.Count; i++)
        {
            var line = lines[i];

            if (!products.TryGetValue(line.ProductId!.Value, out var product) || !product.IsActive)
                return OrderErrors.ProductUnavailable(i);

            if (!prices.TryGetValue(product.Id, out var unitPrice))
                return OrderErrors.ProductNotOnPriceList(i);

            var benefit = SchemeCalculator.BestBenefit(schemes, product.Id, line.Quantity, unitPrice, now);
            order.AddLine(product, line.Quantity, unitPrice, benefit);
        }

        var outstanding = (await _retailerRepository.GetBalanceAsync(retailer.Id, now, cancellationToken)).Outstanding;
        if (outstanding + order.Total > retailer.CreditLimit)
            return OrderErrors.CreditLimitExceeded(retailer.CreditLimit - outstanding, order.Total);

        // Sorted by product so two orders always take row locks in the same order and can't deadlock.
        // Any failure returns before the commit, so the transaction rolls back earlier reservations too.
        var ranLow = new List<Product>();
        foreach (var line in order.Lines.OrderBy(l => l.ProductId))
        {
            var needed = line.Quantity + line.FreeQuantity;
            var reserved = await _productRepository.TryReserveStockAsync(line.ProductId, needed, cancellationToken);

            // Our UPDATE holds the row lock until commit, so this read can't see another order's change.
            var current = await _productRepository.GetByIdReadOnlyAsync(line.ProductId, cancellationToken);
            if (!reserved)
                return OrderErrors.OutOfStock(line.Sku, current?.StockAvailable ?? 0, needed);

            if (current!.JustRanLow(needed))
                ranLow.Add(current);
        }

        // Taken last: it locks the tenant row, so keep that lock as short as possible.
        order.Number = await _tenantRepository.NextOrderNumberAsync(tenantId, cancellationToken);

        _orderRepository.Add(order);

        var placedBy = await _notificationService.CurrentEmployeeNameAsync(cancellationToken) is { } name
            ? $"placed by {name}"
            : "placed through the order link";
        var productCount = order.Lines.Count == 1 ? "1 product" : $"{order.Lines.Count} products";

        var notices = new List<Notice>
        {
            await NotifyAsync(
                tenantId,
                [EmployeeRoles.Approver, EmployeeRoles.Administrator],
                $"New order {order.OrderNumber} from {retailer.Name}: {Money(order.Total)}, {productCount}, {placedBy}",
                $"/orders/{order.Id}",
                cancellationToken)
        };

        foreach (var product in ranLow)
        {
            notices.Add(await NotifyAsync(
                tenantId,
                [EmployeeRoles.DispatchStaff, EmployeeRoles.Administrator],
                $"Low stock: {product.Name} ({product.Sku}) has {product.StockAvailable} left",
                $"/products/{product.Id}/edit",
                cancellationToken));
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        // After the commit, so a rejected order never sends an email.
        foreach (var notice in notices)
            await _notificationService.EmailAsync(notice.Recipients, notice.Message, notice.Link, cancellationToken);

        return MapToDetails(order);
    }

    private static string Money(decimal amount) => amount.ToString("C", IndianFormat);

    private sealed record Notice(IReadOnlyList<StaffContact> Recipients, string Message, string Link);

    private async Task<Notice> NotifyAsync(
        Guid tenantId,
        string[] roles,
        string message,
        string link,
        CancellationToken cancellationToken)
    {
        var recipients = await _notificationService.AddForRolesAsync(tenantId, roles, message, link, cancellationToken);
        return new Notice(recipients, message, link);
    }

    // Bell only, no email: approvals and cancellations happen many times a day.
    private async Task NotifyMovedAsync(Order order, OrderStatus next, CancellationToken cancellationToken)
    {
        string[] roles = next switch
        {
            OrderStatus.Approved => [EmployeeRoles.DispatchStaff, EmployeeRoles.Administrator],
            OrderStatus.Cancelled => [EmployeeRoles.SalesStaff, EmployeeRoles.DispatchStaff, EmployeeRoles.Administrator],
            _ => []
        };

        if (roles.Length == 0)
            return;

        var retailer = await _retailerRepository.GetByIdReadOnlyAsync(order.RetailerId, cancellationToken)
            ?? throw new InvalidOperationException($"Retailer {order.RetailerId} not found.");
        var by = await _notificationService.CurrentEmployeeNameAsync(cancellationToken) is { } name ? $" by {name}" : "";

        var message = $"Order {order.OrderNumber} for {retailer.Name} ({Money(order.Total)}) " +
                      $"was {next.ToString().ToLowerInvariant()}{by}";
        await _notificationService.AddForRolesAsync(order.TenantId, roles, message, $"/orders/{order.Id}", cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    // Same transaction as the dispatch: either the goods leave and are invoiced, or neither happens.
    private async Task IssueInvoiceAsync(Order order, CancellationToken cancellationToken)
    {
        var retailer = await _retailerRepository.GetByIdReadOnlyAsync(order.RetailerId, cancellationToken)
            ?? throw new InvalidOperationException($"Retailer {order.RetailerId} not found.");
        var tenant = await _tenantRepository.GetByIdReadOnlyAsync(order.TenantId, cancellationToken)
            ?? throw new InvalidOperationException($"Tenant {order.TenantId} not found.");

        // Taken last, like the order number, to keep the tenant row locked for as short as possible.
        var number = await _tenantRepository.NextInvoiceNumberAsync(order.TenantId, cancellationToken);

        _invoiceRepository.Add(Invoice.Issue(order, number, tenant.InvoicePrefix, retailer.PaymentTermsDays, DateTime.UtcNow));
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private static OrderResponse MapToResponse(Order order) => new()
    {
        Id = order.Id,
        OrderNumber = order.OrderNumber,
        RetailerId = order.RetailerId,
        Status = order.Status.ToString(),
        Subtotal = order.Subtotal,
        DiscountTotal = order.DiscountTotal,
        Total = order.Total,
        PlacedAtUtc = order.PlacedAtUtc
    };

    private static OrderDetailsResponse MapToDetails(Order order) => new()
    {
        Id = order.Id,
        OrderNumber = order.OrderNumber,
        RetailerId = order.RetailerId,
        Status = order.Status.ToString(),
        Subtotal = order.Subtotal,
        DiscountTotal = order.DiscountTotal,
        Total = order.Total,
        PlacedAtUtc = order.PlacedAtUtc,
        Lines = order.Lines
            .OrderBy(l => l.ProductName)
            .Select(l => new OrderLineResponse
            {
                ProductId = l.ProductId,
                Sku = l.Sku,
                ProductName = l.ProductName,
                Unit = l.Unit,
                Quantity = l.Quantity,
                FreeQuantity = l.FreeQuantity,
                UnitPrice = l.UnitPrice,
                DiscountAmount = l.DiscountAmount,
                LineTotal = l.LineTotal,
                SchemeId = l.SchemeId
            })
            .ToList()
    };
}
