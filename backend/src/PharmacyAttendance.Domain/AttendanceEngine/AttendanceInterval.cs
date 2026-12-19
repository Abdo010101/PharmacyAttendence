namespace PharmacyAttendance.Domain.AttendanceEngine;

/// <summary>A derived session interval (SRS §6.4).</summary>
public sealed record AttendanceInterval(AttendanceIntervalType Type, DateTimeOffset Start, DateTimeOffset End)
{
    public TimeSpan Duration => End - Start;
}
