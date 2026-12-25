using PharmacyAttendance.Application.Common.Interfaces;

namespace PharmacyAttendance.Api.Tests.Features.Employees.TestSupport;

public sealed class FakeDateTimeProvider : IDateTimeProvider
{
    public DateTimeOffset UtcNow { get; set; } = new DateTimeOffset(2026, 12, 25, 10, 0, 0, TimeSpan.Zero);
}
