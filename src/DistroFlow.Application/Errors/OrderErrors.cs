using DistroFlow.Application.Common;
using DistroFlow.Domain.Entities;

namespace DistroFlow.Application.Errors;

public static class OrderErrors
{
    public static readonly Error NotFound = Error.NotFound("Order not found.");

    public static readonly Error RetailerNotFound = Error.Validation("RetailerId", ["Retailer not found."]);

    public static Error CreditLimitExceeded(decimal available, decimal orderTotal) =>
        Error.Conflict(FormattableString.Invariant(
            $"Credit limit exceeded. Available credit: {available:0.00}, order total: {orderTotal:0.00}."));

    public static Error OutOfStock(string sku, int available, int needed) =>
        Error.Conflict($"Not enough stock for {sku}: {available} available, {needed} needed (free units included).");

    public static Error CannotMove(OrderStatus from, OrderStatus to) =>
        Error.Conflict($"An order that is {from} cannot be moved to {to}.");

    public static readonly Error ChangedByAnotherUser =
        Error.Conflict("Someone else changed this order at the same time. Reload it and try again.");

    public static Error ProductUnavailable(int line) =>
        Error.Validation($"Lines[{line}].ProductId", ["Product not found or inactive."]);

    public static Error ProductNotOnPriceList(int line) =>
        Error.Validation($"Lines[{line}].ProductId", ["Product is not on the retailer's price list."]);
}
