using PharmacyAttendance.Application.Common.Interfaces;

namespace PharmacyAttendance.Infrastructure.Services;

public sealed class DateTimeProvider : IDateTimeProvider
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
