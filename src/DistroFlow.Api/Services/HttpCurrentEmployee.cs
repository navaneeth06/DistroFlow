using DistroFlow.Application.Common;
using DistroFlow.Application.Interfaces.Identity;

namespace DistroFlow.Api.Services;

public class HttpCurrentEmployee(IHttpContextAccessor httpContextAccessor) : ICurrentEmployee
{
    public Guid? EmployeeId
    {
        get
        {
            var value = httpContextAccessor.HttpContext?.User.FindFirst(AppClaimTypes.EmployeeId)?.Value;
            return Guid.TryParse(value, out var employeeId) ? employeeId : null;
        }
    }
}
