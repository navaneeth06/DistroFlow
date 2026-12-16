namespace DistroFlow.Application.Interfaces.Identity;

// Null for anonymous requests and for a retailer's order-link session.
public interface ICurrentEmployee
{
    Guid? EmployeeId { get; }
}
