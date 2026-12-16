namespace PharmacyAttendance.Application.Features.Employees;

public sealed record CreateEmployeeRequest(string FullName, string Mobile, string? JobTitle, string Role, Guid[] BranchIds, Guid[]? ManagedBranchIds);
public sealed record UpdateEmployeeRequest(string FullName, string Mobile, string? JobTitle, string Role, Guid[] BranchIds, Guid[]? ManagedBranchIds);
public sealed record EmployeeDto(Guid Id, string FullName, string Mobile, string? JobTitle, string Role, string Status, Guid[] BranchIds);
public sealed record InviteCodeResponse(Guid EmployeeId, string InviteCode, DateTimeOffset ExpiresAt);

/// <summary>FR-EMP-003: filter by branch and status, search by name. "Current state" (inside/outside/absent) needs the attendance engine (§6, P2) and is not implemented yet.</summary>
public sealed record EmployeeListQuery(Guid? BranchId, string? Status, string? Search);
