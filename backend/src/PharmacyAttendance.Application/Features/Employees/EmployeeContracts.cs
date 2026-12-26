namespace PharmacyAttendance.Application.Features.Employees;

public sealed record CreateEmployeeRequest(string FullName, string Mobile, string? JobTitle, string Role, Guid[] BranchIds, Guid[]? ManagedBranchIds);
public sealed record EmployeeDto(Guid Id, string FullName, string Mobile, string? JobTitle, string Role, string Status, Guid[] BranchIds);
public sealed record InviteCodeResponse(Guid EmployeeId, string InviteCode, DateTimeOffset ExpiresAt);

// FR-EMP-004: one entry per weekday (Sunday=0..Saturday=6). A day is either day off,
// or has a shift start/end plus the branch it applies to (one shift per day in MVP).
public sealed record WeeklyScheduleEntryRequest(int Weekday, bool IsDayOff, TimeOnly? ShiftStart, TimeOnly? ShiftEnd, Guid? BranchId);
public sealed record SetWeeklyScheduleRequest(IReadOnlyList<WeeklyScheduleEntryRequest> Days);

public sealed record WeeklyScheduleEntryDto(int Weekday, bool IsDayOff, TimeOnly? ShiftStart, TimeOnly? ShiftEnd, Guid? BranchId);
