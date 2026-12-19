namespace PharmacyAttendance.Domain.AttendanceEngine;

/// <summary>Interval classification after OUTSIDE is split against approved exit windows (SRS §6.4).</summary>
public enum AttendanceIntervalType
{
    Active,
    OutsidePermitted,
    OutsideUnpermitted
}
