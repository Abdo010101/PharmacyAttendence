using Microsoft.AspNetCore.Mvc;

namespace PharmacyAttendance.Api.Controllers;

[ApiController]
[Route("api/v1/app")]
public sealed class AppController(IConfiguration config) : ControllerBase
{
    [HttpGet("config")]
    public IActionResult GetConfig()
    {
        return Ok(new
        {
            minSupportedVersion = config["App:MinSupportedVersion"] ?? "1.0.0",
            consentVersion = config["App:ConsentVersion"] ?? "2026-11-v1",
            serverTimeUtc = DateTimeOffset.UtcNow
        });
    }
}
