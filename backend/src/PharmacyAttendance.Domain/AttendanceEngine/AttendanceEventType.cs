namespace PharmacyAttendance.Domain.AttendanceEngine;

/// <summary>
/// Event types consumed by <see cref="AttendanceEngine.Recompute"/> (SRS §6.3/§6.4).
/// Events that do not affect interval derivation (HEARTBEAT, PERMISSION_CHANGED, MOCK_DETECTED, ...)
/// are out of scope for this pure engine and are handled at the Application/Infrastructure layer.
/// </summary>
public enum AttendanceEventType
{
    GeofenceExitDetected,
    GeofenceEnter,
    ExitConfirmed,
    CheckOut,
    AutoCheckoutOutside,
    AutoClosedMax
}
