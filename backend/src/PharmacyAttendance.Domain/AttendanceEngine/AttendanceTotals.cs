namespace PharmacyAttendance.Domain.AttendanceEngine;

/// <summary>Session totals derived from intervals (SRS §6.5).</summary>
public sealed record AttendanceTotals(
    long WorkedSeconds,
    long OutsidePermittedSeconds,
    long OutsideUnpermittedSeconds,
    int Violations);
