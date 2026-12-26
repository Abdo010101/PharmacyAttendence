using Microsoft.EntityFrameworkCore;
using PharmacyAttendance.Application.Common.Interfaces;
using PharmacyAttendance.Infrastructure.Persistence;

namespace PharmacyAttendance.Api.Tests.Features.Employees.ScheduleTestSupport;

public static class TestDbContextFactory
{
    public static AppDbContext Create(ICurrentUser? currentUser = null)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new AppDbContext(options, currentUser);
    }
}
