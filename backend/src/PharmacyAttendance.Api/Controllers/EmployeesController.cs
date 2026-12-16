using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmacyAttendance.Application.Common.Interfaces;
using PharmacyAttendance.Application.Features.Employees;
using PharmacyAttendance.Domain.Common;

namespace PharmacyAttendance.Api.Controllers;

[ApiController]
[Route("api/v1/employees")]
[Authorize(Policy = "ManagerOrOwner")]
public sealed class EmployeesController(IEmployeeService employeeService) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateEmployeeRequest request, CancellationToken ct)
    {
        var result = await employeeService.CreateAsync(request, ct);
        return FromResult(result, created: true);
    }

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] Guid? branchId, [FromQuery] string? status, [FromQuery] string? search, CancellationToken ct)
    {
        var result = await employeeService.ListAsync(new EmployeeListQuery(branchId, status, search), ct);
        return FromResult(result);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var result = await employeeService.GetByIdAsync(id, ct);
        return FromResult(result);
    }

    [HttpPatch("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateEmployeeRequest request, CancellationToken ct)
    {
        var result = await employeeService.UpdateAsync(id, request, ct);
        return FromResult(result);
    }

    [HttpPost("{id:guid}/deactivate")]
    [Authorize(Policy = "OwnerOnly")]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken ct)
    {
        var result = await employeeService.DeactivateAsync(id, ct);
        return result.IsSuccess ? Ok(new { ok = true }) : Error(result.Error);
    }

    [HttpPost("{id:guid}/reset-device")]
    public async Task<IActionResult> ResetDevice(Guid id, CancellationToken ct)
    {
        var result = await employeeService.ResetDeviceAsync(id, ct);
        return result.IsSuccess ? Ok(new { ok = true }) : Error(result.Error);
    }

    private IActionResult FromResult<T>(Result<T> result, bool created = false)
    {
        if (result.IsSuccess)
            return created ? StatusCode(StatusCodes.Status201Created, result.Value) : Ok(result.Value);
        return Error(result.Error);
    }

    private IActionResult Error(Error error) =>
        StatusCode(MapStatus(error.Code), new { error = new { code = error.Code, message = error.Message, details = error.Details ?? new { } } });

    private static int MapStatus(string code) => code switch
    {
        "FORBIDDEN" => StatusCodes.Status403Forbidden,
        "NOT_FOUND" => StatusCodes.Status404NotFound,
        "MOBILE_TAKEN" => StatusCodes.Status409Conflict,
        _ => StatusCodes.Status400BadRequest
    };
}
