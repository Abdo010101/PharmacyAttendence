namespace PharmacyAttendance.Domain.AttendanceEngine;

/// <summary>Result of classifying a fix against a branch geofence (SRS §6.2).</summary>
public enum FixClassification
{
    IgnoredMock,
    IgnoredLowAccuracy,
    Inside,
    Outside,
    Buffer
}
