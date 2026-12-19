namespace PharmacyAttendance.Domain.AttendanceEngine;

/// <summary>A single device location sample, as evaluated by SRS §6.2.</summary>
public sealed record LocationFix(double Latitude, double Longitude, double AccuracyMeters, bool IsMock);
