namespace DistroFlow.Domain.Billing;

// Worked out from orders, invoices and payments every time; never stored, so it can't drift.
public sealed record RetailerBalance(decimal UnbilledOrders, decimal Invoiced, decimal Paid, decimal InvoicedPastDue)
{
    // Open orders count before they're invoiced, so they can't slip past the credit limit.
    public decimal Outstanding => UnbilledOrders + Invoiced - Paid;

    // Payments settle the earliest-due invoices first, so they cover past-due ones before anything else.
    public decimal Overdue => Math.Max(0m, InvoicedPastDue - Paid);
}
