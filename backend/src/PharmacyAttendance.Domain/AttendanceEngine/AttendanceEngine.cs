namespace PharmacyAttendance.Domain.AttendanceEngine;

/// <summary>
/// Pure, I/O-free attendance engine (SRS §6, normative). Derives session intervals and totals
/// from an ordered event stream. See <see cref="FixClassifier"/> for fix classification (§6.2).
/// </summary>
public static class AttendanceEngine
{
    private enum SessionState
    {
        ActiveInside,
        ExitPending,
        Outside
    }

    /// <summary>
    /// Derives session intervals from the ordered event list (SRS §6.4), then splits every OUTSIDE
    /// span against the employee's approved EXIT request windows (BR-7) into OutsidePermitted /
    /// OutsideUnpermitted. Recomputable at any time from the full event history.
    /// </summary>
    public static AttendanceRecomputeResult Recompute(
        DateTimeOffset checkInAt,
        IReadOnlyList<AttendanceEvent> events,
        IReadOnlyList<ApprovedExitWindow>? approvedExitWindows = null)
    {
        approvedExitWindows ??= Array.Empty<ApprovedExitWindow>();

        var ordered = events.OrderBy(e => e.EffectiveTime).ToList();
        var rawActiveOrOutside = new List<(bool IsActive, DateTimeOffset Start, DateTimeOffset End)>();

        var state = SessionState.ActiveInside;
        var cursor = checkInAt;
        var pendingExitAt = checkInAt;
        var blipCount = 0;

        foreach (var e in ordered)
        {
            var terminate = false;

            switch (e.Type)
            {
                case AttendanceEventType.GeofenceExitDetected when state == SessionState.ActiveInside:
                    pendingExitAt = e.EffectiveTime;
                    state = SessionState.ExitPending;
                    break;

                case AttendanceEventType.GeofenceEnter when state == SessionState.ExitPending:
                    // AC1 (FR-ATT-005): returned within the grace period, no pause — just a logged blip.
                    blipCount++;
                    state = SessionState.ActiveInside;
                    break;

                case AttendanceEventType.ExitConfirmed when state == SessionState.ExitPending:
                    // BR-5: the pause backdates to the first outside fix.
                    rawActiveOrOutside.Add((true, cursor, pendingExitAt));
                    cursor = pendingExitAt;
                    state = SessionState.Outside;
                    break;

                case AttendanceEventType.GeofenceEnter when state == SessionState.Outside:
                    // BR-6: resumes automatically from the first inside fix.
                    rawActiveOrOutside.Add((false, cursor, e.EffectiveTime));
                    cursor = e.EffectiveTime;
                    state = SessionState.ActiveInside;
                    break;

                case AttendanceEventType.CheckOut:
                case AttendanceEventType.AutoCheckoutOutside:
                case AttendanceEventType.AutoClosedMax:
                    switch (state)
                    {
                        case SessionState.ActiveInside:
                            rawActiveOrOutside.Add((true, cursor, e.EffectiveTime));
                            break;

                        case SessionState.ExitPending:
                            // The exit never got confirmed; only the active portion before it counts.
                            rawActiveOrOutside.Add((true, cursor, pendingExitAt));
                            break;

                        case SessionState.Outside when e.Type == AttendanceEventType.CheckOut:
                            // FR-ATT-007 AC2: check-out backdates to the exit start; the outside time
                            // after the exit is not counted (and is not a violation either).
                            break;

                        case SessionState.Outside:
                            // BR-10/BR-11: the exit ran unattended until the job fired. That elapsed
                            // outside span still counts toward unpermitted time/violations (§6.8 #6),
                            // even though the session is considered closed at the exit start time.
                            rawActiveOrOutside.Add((false, cursor, e.EffectiveTime));
                            break;
                    }

                    terminate = true;
                    break;
            }

            if (terminate)
            {
                break;
            }
        }

        var intervals = new List<AttendanceInterval>();
        foreach (var (isActive, start, end) in rawActiveOrOutside)
        {
            if (isActive)
            {
                intervals.Add(new AttendanceInterval(AttendanceIntervalType.Active, start, end));
            }
            else
            {
                intervals.AddRange(SplitOutside(start, end, approvedExitWindows));
            }
        }

        return new AttendanceRecomputeResult(intervals, blipCount);
    }

    /// <summary>Computes session totals from derived intervals (SRS §6.5).</summary>
    public static AttendanceTotals ComputeTotals(
        IReadOnlyList<AttendanceInterval> intervals,
        int autoCheckoutOutsideEventCount,
        int mockDetectedEventCount,
        bool permittedExitCountsAsWorked)
    {
        long activeSeconds = 0;
        long permittedSeconds = 0;
        long unpermittedSeconds = 0;
        var durationViolations = 0;

        foreach (var interval in intervals)
        {
            var seconds = (long)interval.Duration.TotalSeconds;
            switch (interval.Type)
            {
                case AttendanceIntervalType.Active:
                    activeSeconds += seconds;
                    break;
                case AttendanceIntervalType.OutsidePermitted:
                    permittedSeconds += seconds;
                    break;
                case AttendanceIntervalType.OutsideUnpermitted:
                    unpermittedSeconds += seconds;
                    if (seconds >= 60)
                    {
                        durationViolations++;
                    }

                    break;
            }
        }

        var workedSeconds = activeSeconds + (permittedExitCountsAsWorked ? permittedSeconds : 0);
        var violations = durationViolations + autoCheckoutOutsideEventCount + mockDetectedEventCount;

        return new AttendanceTotals(workedSeconds, permittedSeconds, unpermittedSeconds, violations);
    }

    /// <summary>BR-12: a session belongs to the local date of its check-in, even if it crosses midnight.</summary>
    public static DateOnly SessionLocalDate(DateTimeOffset checkInAt) => DateOnly.FromDateTime(checkInAt.Date);

    private static IEnumerable<AttendanceInterval> SplitOutside(
        DateTimeOffset start,
        DateTimeOffset end,
        IReadOnlyList<ApprovedExitWindow> approvedExitWindows)
    {
        if (end <= start)
        {
            yield break;
        }

        var boundaries = new SortedSet<DateTimeOffset> { start, end };
        foreach (var window in approvedExitWindows)
        {
            if (window.Start > start && window.Start < end)
            {
                boundaries.Add(window.Start);
            }

            if (window.End > start && window.End < end)
            {
                boundaries.Add(window.End);
            }
        }

        var points = boundaries.ToList();
        AttendanceIntervalType? pendingType = null;
        var pendingStart = start;

        for (var i = 0; i < points.Count - 1; i++)
        {
            var segmentStart = points[i];
            var segmentEnd = points[i + 1];
            var midpoint = segmentStart + TimeSpan.FromTicks((segmentEnd - segmentStart).Ticks / 2);
            var isPermitted = approvedExitWindows.Any(w => w.Start <= midpoint && midpoint < w.End);
            var type = isPermitted ? AttendanceIntervalType.OutsidePermitted : AttendanceIntervalType.OutsideUnpermitted;

            if (pendingType is null)
            {
                pendingType = type;
                pendingStart = segmentStart;
            }
            else if (pendingType != type)
            {
                yield return new AttendanceInterval(pendingType.Value, pendingStart, segmentStart);
                pendingType = type;
                pendingStart = segmentStart;
            }
        }

        if (pendingType is not null)
        {
            yield return new AttendanceInterval(pendingType.Value, pendingStart, end);
        }
    }
}
