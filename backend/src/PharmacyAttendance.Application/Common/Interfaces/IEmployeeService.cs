using PharmacyAttendance.Application.Features.Employees;
using PharmacyAttendance.Domain.Common;

namespace PharmacyAttendance.Application.Common.Interfaces;

public interface IEmployeeService
{
    Task<Result<InviteCodeResponse>> CreateAsync(CreateEmployeeRequest request, CancellationToken ct);
    Task<Result> ResetDeviceAsync(Guid employeeId, CancellationToken ct);
    Task<Result<IReadOnlyList<EmployeeDto>>> ListAsync(EmployeeListQuery query, CancellationToken ct);
    Task<Result<EmployeeDto>> GetByIdAsync(Guid id, CancellationToken ct);
    Task<Result<EmployeeDto>> UpdateAsync(Guid id, UpdateEmployeeRequest request, CancellationToken ct);
    Task<Result> DeactivateAsync(Guid id, CancellationToken ct);
}
