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

    [HttpPost("{id:guid}/reset-device")]
    public async Task<IActionResult> ResetDevice(Guid id, CancellationToken ct)
    {
        var result = await employeeService.ResetDeviceAsync(id, ct);
        return result.IsSuccess ? Ok(new { ok = true }) : Error(result.Error);
    }

    [HttpPut("{id:guid}/schedule")]
    [Authorize(Policy = "OwnerOnly")]
    public async Task<IActionResult> SetSchedule(Guid id, [FromBody] SetWeeklyScheduleRequest request, CancellationToken ct)
    {
        var result = await employeeService.SetScheduleAsync(id, request, ct);
        return FromResult(result);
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
