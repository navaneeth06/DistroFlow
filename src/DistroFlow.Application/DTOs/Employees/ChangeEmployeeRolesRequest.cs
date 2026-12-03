using DistroFlow.Application.Validators;

namespace DistroFlow.Application.DTOs.Employees;

public class ChangeEmployeeRolesRequest
{
    [ValidEmployeeRoles]
    public List<string> Roles { get; set; } = [];
}
