namespace PharmacyAttendance.Domain.AttendanceEngine;

/// <summary>An ordered session event as consumed by interval derivation (SRS §6.4).</summary>
public sealed record AttendanceEvent(AttendanceEventType Type, DateTimeOffset EffectiveTime);
