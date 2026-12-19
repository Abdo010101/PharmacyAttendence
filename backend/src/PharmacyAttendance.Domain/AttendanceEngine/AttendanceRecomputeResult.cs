namespace PharmacyAttendance.Domain.AttendanceEngine;

/// <summary>Output of <see cref="AttendanceEngine.Recompute"/> (SRS §6.4).</summary>
public sealed record AttendanceRecomputeResult(IReadOnlyList<AttendanceInterval> Intervals, int BlipCount);
