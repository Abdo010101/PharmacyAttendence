using PharmacyAttendance.Application.Features.Branches;
using PharmacyAttendance.Domain.Common;

namespace PharmacyAttendance.Application.Common.Interfaces;

public interface IBranchService
{
    Task<Result<BranchDto>> CreateAsync(CreateBranchRequest request, CancellationToken ct);
    Task<Result<IReadOnlyList<BranchDto>>> ListAsync(CancellationToken ct);
    Task<Result<BranchDto>> GetByIdAsync(Guid id, CancellationToken ct);
    Task<Result<BranchDto>> UpdateAsync(Guid id, UpdateBranchRequest request, CancellationToken ct);
    Task<Result> DeactivateAsync(Guid id, CancellationToken ct);
}
