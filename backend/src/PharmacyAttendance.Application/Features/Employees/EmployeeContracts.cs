namespace PharmacyAttendance.Application.Features.Employees;

public sealed record CreateEmployeeRequest(string FullName, string Mobile, string? JobTitle, string Role, Guid[] BranchIds, Guid[]? ManagedBranchIds);
public sealed record EmployeeDto(Guid Id, string FullName, string Mobile, string? JobTitle, string Role, string Status, Guid[] BranchIds);
public sealed record InviteCodeResponse(Guid EmployeeId, string InviteCode, DateTimeOffset ExpiresAt);
