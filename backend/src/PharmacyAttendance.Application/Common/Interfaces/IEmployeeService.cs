using PharmacyAttendance.Application.Features.Employees;
using PharmacyAttendance.Domain.Common;

namespace PharmacyAttendance.Application.Common.Interfaces;

public interface IEmployeeService
{
    Task<Result<InviteCodeResponse>> CreateAsync(CreateEmployeeRequest request, CancellationToken ct);
    Task<Result> ResetDeviceAsync(Guid employeeId, CancellationToken ct);
    Task<Result<IReadOnlyList<WeeklyScheduleEntryDto>>> SetScheduleAsync(Guid employeeId, SetWeeklyScheduleRequest request, CancellationToken ct);
}
