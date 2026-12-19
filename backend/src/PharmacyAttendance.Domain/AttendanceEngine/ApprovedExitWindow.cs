namespace PharmacyAttendance.Domain.AttendanceEngine;

/// <summary>An APPROVED EXIT request window used to split OUTSIDE time (SRS §6.4, BR-7).</summary>
public sealed record ApprovedExitWindow(DateTimeOffset Start, DateTimeOffset End);
