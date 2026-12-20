using PharmacyAttendance.Application.Common.Interfaces;

namespace PharmacyAttendance.Api.Tests.TestSupport;

public sealed class TestDateTimeProvider : IDateTimeProvider
{
    public DateTimeOffset UtcNow { get; set; } = new(2026, 12, 20, 0, 0, 0, TimeSpan.Zero);
}
