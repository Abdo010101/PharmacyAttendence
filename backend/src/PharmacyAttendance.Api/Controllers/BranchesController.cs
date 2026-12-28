using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmacyAttendance.Application.Common.Interfaces;
using PharmacyAttendance.Application.Features.Branches;
using PharmacyAttendance.Domain.Common;

namespace PharmacyAttendance.Api.Controllers;

[ApiController]
[Route("api/v1/branches")]
[Authorize]
public sealed class BranchesController(IBranchService branchService) : ControllerBase
{
    [HttpPost]
    [Authorize(Policy = "OwnerOnly")]
    public async Task<IActionResult> Create([FromBody] CreateBranchRequest request, CancellationToken ct)
    {
        var result = await branchService.CreateAsync(request, ct);
        return FromResult(result, created: true);
    }

    [HttpGet]
    [Authorize(Policy = "ManagerOrOwner")]
    public async Task<IActionResult> List(CancellationToken ct)
    {
        var result = await branchService.ListAsync(ct);
        return FromResult(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = "OwnerOnly")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var result = await branchService.GetByIdAsync(id, ct);
        return FromResult(result);
    }

    [HttpPatch("{id:guid}")]
    [Authorize(Policy = "OwnerOnly")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateBranchRequest request, CancellationToken ct)
    {
        var result = await branchService.UpdateAsync(id, request, ct);
        return FromResult(result);
    }

    [HttpPost("{id:guid}/deactivate")]
    [Authorize(Policy = "OwnerOnly")]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken ct)
    {
        var result = await branchService.DeactivateAsync(id, ct);
        return FromResult(result);
    }

    private IActionResult FromResult<T>(Result<T> result, bool created = false)
    {
        if (result.IsSuccess)
            return created ? StatusCode(StatusCodes.Status201Created, result.Value) : Ok(result.Value);
        return StatusCode(MapStatus(result.Error.Code), new { error = new { code = result.Error.Code, message = result.Error.Message, details = result.Error.Details ?? new { } } });
    }

    private IActionResult FromResult(Result result)
    {
        if (result.IsSuccess)
            return NoContent();
        return StatusCode(MapStatus(result.Error.Code), new { error = new { code = result.Error.Code, message = result.Error.Message, details = result.Error.Details ?? new { } } });
    }

    private static int MapStatus(string code) => code switch
    {
        "FORBIDDEN" => StatusCodes.Status403Forbidden,
        "NOT_FOUND" => StatusCodes.Status404NotFound,
        "MOBILE_TAKEN" => StatusCodes.Status409Conflict,
        _ => StatusCodes.Status400BadRequest
    };
}
