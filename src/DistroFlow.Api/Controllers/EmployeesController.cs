using DistroFlow.Api.Extensions;
using DistroFlow.Application.DTOs.Common;
using DistroFlow.Application.DTOs.Employees;
using DistroFlow.Application.Interfaces.Services;
using DistroFlow.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DistroFlow.Api.Controllers;

[ApiController]
[Authorize(Roles = EmployeeRoles.Administrator)]
[Route("api/v1/employees")]
public class EmployeesController : ControllerBase
{
    private readonly IEmployeeService _employeeService;

    public EmployeesController(IEmployeeService employeeService)
    {
        _employeeService = employeeService;
    }

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] PageRequest request, CancellationToken cancellationToken) =>
        Ok(await _employeeService.ListAsync(request, cancellationToken));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken) =>
        this.ToActionResult(await _employeeService.GetByIdAsync(id, cancellationToken));

    [HttpPost]
    public async Task<IActionResult> Invite(
        [FromBody] InviteEmployeeRequest request,
        CancellationToken cancellationToken) =>
        this.ToCreatedResult(await _employeeService.InviteAsync(request, cancellationToken));

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdateEmployeeRequest request,
        CancellationToken cancellationToken) =>
        this.ToActionResult(await _employeeService.UpdateAsync(id, request, cancellationToken));

    [HttpPut("{id:guid}/roles")]
    public async Task<IActionResult> ChangeRoles(
        Guid id,
        [FromBody] ChangeEmployeeRolesRequest request,
        CancellationToken cancellationToken) =>
        this.ToActionResult(await _employeeService.ChangeRolesAsync(id, request, cancellationToken));

    [HttpPost("{id:guid}/deactivate")]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken cancellationToken) =>
        this.ToActionResult(await _employeeService.DeactivateAsync(id, cancellationToken));

    [HttpPost("{id:guid}/reactivate")]
    public async Task<IActionResult> Reactivate(Guid id, CancellationToken cancellationToken) =>
        this.ToActionResult(await _employeeService.ReactivateAsync(id, cancellationToken));

    [HttpPost("{id:guid}/anonymise")]
    public async Task<IActionResult> Anonymise(Guid id, CancellationToken cancellationToken) =>
        this.ToActionResult(await _employeeService.AnonymiseAsync(id, cancellationToken));

    [HttpPost("{id:guid}/resend-invite")]
    public async Task<IActionResult> ResendInvite(Guid id, CancellationToken cancellationToken) =>
        this.ToAcceptedResult(await _employeeService.ResendInviteAsync(id, cancellationToken));
}
