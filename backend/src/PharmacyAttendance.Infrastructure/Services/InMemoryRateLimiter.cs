using System.Collections.Concurrent;
using PharmacyAttendance.Application.Common.Interfaces;

namespace PharmacyAttendance.Infrastructure.Services;

/// <summary>Single-instance fixed-window rate limiter (NFR-SEC-006). Good enough for the
/// current single-node deployment; a multi-instance deployment would need a shared store
/// (e.g. Redis) instead.</summary>
public sealed class InMemoryRateLimiter(IDateTimeProvider clock) : IRateLimiter
{
    private sealed class Window
    {
        public DateTimeOffset StartedAt;
        public int Count;
    }

    private readonly ConcurrentDictionary<string, Window> _windows = new();

    public bool TryAcquire(string key, int permitLimit, TimeSpan window)
    {
        var now = clock.UtcNow;
        var state = _windows.GetOrAdd(key, _ => new Window { StartedAt = now, Count = 0 });

        lock (state)
        {
            if (now - state.StartedAt >= window)
            {
                state.StartedAt = now;
                state.Count = 0;
            }

            if (state.Count >= permitLimit)
                return false;

            state.Count++;
            return true;
        }
    }
}
