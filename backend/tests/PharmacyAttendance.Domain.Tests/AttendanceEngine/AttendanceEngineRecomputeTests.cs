using PharmacyAttendance.Domain.AttendanceEngine;

namespace PharmacyAttendance.Domain.Tests.AttendanceEngine;

/// <summary>SRS §6.8 worked examples, automated as TC-CALC-01..07.</summary>
public class AttendanceEngineRecomputeTests
{
    private static readonly DateTimeOffset Monday = new(2026, 1, 5, 0, 0, 0, TimeSpan.Zero);

    private static DateTimeOffset At(int hour, int minute = 0, int daysOffset = 0) =>
        Monday.AddDays(daysOffset).AddHours(hour).AddMinutes(minute);

    [Fact]
    public void TcCalc01_NoExits_WorkedEightHours()
    {
        var checkInAt = At(9);
        var events = new[] { new AttendanceEvent(AttendanceEventType.CheckOut, At(17)) };

        var result = PharmacyAttendance.Domain.AttendanceEngine.AttendanceEngine.Recompute(checkInAt, events);
        var totals = PharmacyAttendance.Domain.AttendanceEngine.AttendanceEngine.ComputeTotals(
            result.Intervals, autoCheckoutOutsideEventCount: 0, mockDetectedEventCount: 0, permittedExitCountsAsWorked: false);

        Assert.Equal(TimeSpan.FromHours(8).TotalSeconds, totals.WorkedSeconds);
        Assert.Equal(0, totals.OutsideUnpermittedSeconds);
        Assert.Equal(0, totals.Violations);
    }

    [Fact]
    public void TcCalc02_ExitWithinGrace_IsBlipNotPause()
    {
        var checkInAt = At(9);
        var events = new[]
        {
            new AttendanceEvent(AttendanceEventType.GeofenceExitDetected, At(11, 0)),
            new AttendanceEvent(AttendanceEventType.GeofenceEnter, At(11, 2)),
            new AttendanceEvent(AttendanceEventType.CheckOut, At(17))
        };

        var result = PharmacyAttendance.Domain.AttendanceEngine.AttendanceEngine.Recompute(checkInAt, events);
        var totals = PharmacyAttendance.Domain.AttendanceEngine.AttendanceEngine.ComputeTotals(
            result.Intervals, autoCheckoutOutsideEventCount: 0, mockDetectedEventCount: 0, permittedExitCountsAsWorked: false);

        Assert.Equal(1, result.BlipCount);
        Assert.Single(result.Intervals);
        Assert.Equal(TimeSpan.FromHours(8).TotalSeconds, totals.WorkedSeconds);
        Assert.Equal(0, totals.OutsideUnpermittedSeconds);
    }

    [Fact]
    public void TcCalc03_ConfirmedExitNoApproval_WorkedSevenTwentyUnpermittedForty()
    {
        var checkInAt = At(9);
        var events = new[]
        {
            new AttendanceEvent(AttendanceEventType.GeofenceExitDetected, At(11, 0)),
            new AttendanceEvent(AttendanceEventType.ExitConfirmed, At(11, 3)),
            new AttendanceEvent(AttendanceEventType.GeofenceEnter, At(11, 40)),
            new AttendanceEvent(AttendanceEventType.CheckOut, At(17))
        };

        var result = PharmacyAttendance.Domain.AttendanceEngine.AttendanceEngine.Recompute(checkInAt, events);
        var totals = PharmacyAttendance.Domain.AttendanceEngine.AttendanceEngine.ComputeTotals(
            result.Intervals, autoCheckoutOutsideEventCount: 0, mockDetectedEventCount: 0, permittedExitCountsAsWorked: false);

        Assert.Equal(TimeSpan.FromHours(7).Add(TimeSpan.FromMinutes(20)).TotalSeconds, totals.WorkedSeconds);
        Assert.Equal(TimeSpan.FromMinutes(40).TotalSeconds, totals.OutsideUnpermittedSeconds);
        Assert.Equal(0, totals.OutsidePermittedSeconds);
        Assert.Equal(1, totals.Violations);
    }

    [Fact]
    public void TcCalc04_ConfirmedExitWithPartialApproval_SplitsPermittedAndUnpermitted()
    {
        var checkInAt = At(9);
        var events = new[]
        {
            new AttendanceEvent(AttendanceEventType.GeofenceExitDetected, At(11, 0)),
            new AttendanceEvent(AttendanceEventType.ExitConfirmed, At(11, 3)),
            new AttendanceEvent(AttendanceEventType.GeofenceEnter, At(11, 40)),
            new AttendanceEvent(AttendanceEventType.CheckOut, At(17))
        };
        var approvedWindows = new[] { new ApprovedExitWindow(At(11, 0), At(11, 30)) };

        var result = PharmacyAttendance.Domain.AttendanceEngine.AttendanceEngine.Recompute(checkInAt, events, approvedWindows);
        var totals = PharmacyAttendance.Domain.AttendanceEngine.AttendanceEngine.ComputeTotals(
            result.Intervals, autoCheckoutOutsideEventCount: 0, mockDetectedEventCount: 0, permittedExitCountsAsWorked: false);

        Assert.Equal(TimeSpan.FromHours(7).Add(TimeSpan.FromMinutes(20)).TotalSeconds, totals.WorkedSeconds);
        Assert.Equal(TimeSpan.FromMinutes(30).TotalSeconds, totals.OutsidePermittedSeconds);
        Assert.Equal(TimeSpan.FromMinutes(10).TotalSeconds, totals.OutsideUnpermittedSeconds);
        Assert.Equal(1, totals.Violations);
    }

    [Fact]
    public void TcCalc05_ConfirmedExitFullyApproved_NoUnpermittedNoViolation()
    {
        var checkInAt = At(9);
        var events = new[]
        {
            new AttendanceEvent(AttendanceEventType.GeofenceExitDetected, At(11, 0)),
            new AttendanceEvent(AttendanceEventType.ExitConfirmed, At(11, 3)),
            new AttendanceEvent(AttendanceEventType.GeofenceEnter, At(11, 40)),
            new AttendanceEvent(AttendanceEventType.CheckOut, At(17))
        };
        var approvedWindows = new[] { new ApprovedExitWindow(At(10, 45), At(12, 0)) };

        var result = PharmacyAttendance.Domain.AttendanceEngine.AttendanceEngine.Recompute(checkInAt, events, approvedWindows);
        var totals = PharmacyAttendance.Domain.AttendanceEngine.AttendanceEngine.ComputeTotals(
            result.Intervals, autoCheckoutOutsideEventCount: 0, mockDetectedEventCount: 0, permittedExitCountsAsWorked: false);

        Assert.Equal(TimeSpan.FromMinutes(40).TotalSeconds, totals.OutsidePermittedSeconds);
        Assert.Equal(0, totals.OutsideUnpermittedSeconds);
        Assert.Equal(0, totals.Violations);
    }

    [Fact]
    public void TcCalc06_NeverReturnsAutoCheckout_ClosesAtExitStartWithTwoViolations()
    {
        var checkInAt = At(9);
        var events = new[]
        {
            // BR-5: the pause backdates to the first outside fix (exit_detected_at), not the
            // confirmation time, so the active interval ends at 13:00.
            new AttendanceEvent(AttendanceEventType.GeofenceExitDetected, At(13, 0)),
            new AttendanceEvent(AttendanceEventType.ExitConfirmed, At(13, 3)),
            new AttendanceEvent(AttendanceEventType.AutoCheckoutOutside, At(14, 30))
        };

        var result = PharmacyAttendance.Domain.AttendanceEngine.AttendanceEngine.Recompute(checkInAt, events);
        var totals = PharmacyAttendance.Domain.AttendanceEngine.AttendanceEngine.ComputeTotals(
            result.Intervals, autoCheckoutOutsideEventCount: 1, mockDetectedEventCount: 0, permittedExitCountsAsWorked: false);

        Assert.Equal(TimeSpan.FromHours(4).TotalSeconds, totals.WorkedSeconds);
        Assert.Equal(2, totals.Violations);
    }

    [Fact]
    public void TcCalc07_OvernightSession_BelongsToCheckInLocalDate()
    {
        var checkInAt = At(22); // Monday 22:00
        var checkOutAt = At(6, daysOffset: 1); // Tuesday 06:00
        var events = new[] { new AttendanceEvent(AttendanceEventType.CheckOut, checkOutAt) };

        var result = PharmacyAttendance.Domain.AttendanceEngine.AttendanceEngine.Recompute(checkInAt, events);
        var totals = PharmacyAttendance.Domain.AttendanceEngine.AttendanceEngine.ComputeTotals(
            result.Intervals, autoCheckoutOutsideEventCount: 0, mockDetectedEventCount: 0, permittedExitCountsAsWorked: false);

        Assert.Equal(TimeSpan.FromHours(8).TotalSeconds, totals.WorkedSeconds);
        Assert.Equal(
            DateOnly.FromDateTime(Monday.Date),
            PharmacyAttendance.Domain.AttendanceEngine.AttendanceEngine.SessionLocalDate(checkInAt));
    }
}
