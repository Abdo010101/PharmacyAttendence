using Microsoft.AspNetCore.Authorization;

namespace PharmacyAttendance.Api.Authorization;

/// <summary>
/// SRS §10.1: requests authenticated as an attendance role (Employee/Manager) must send the
/// <c>X-Device-Id</c> header, and it must match the device the account is bound to (the
/// token's <c>device_id</c> claim, set at login/activation per BR-15). Attached to the
/// <c>AttendanceRole</c> policy so any endpoint that uses it gets this check for free.
/// </summary>
public sealed class DeviceBoundRequirement : IAuthorizationRequirement;
