using PharmacyAttendance.Application.Common.Interfaces;

namespace PharmacyAttendance.Api.Tests.Features.Employees.ScheduleTestSupport;

public sealed class FakeDateTimeProvider : IDateTimeProvider
{
    public DateTimeOffset UtcNow { get; set; } = new(2026, 12, 26, 0, 0, 0, TimeSpan.Zero);
}
