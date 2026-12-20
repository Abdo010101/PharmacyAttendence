using PharmacyAttendance.Application.Features.Branches;
using PharmacyAttendance.Domain.Common;

namespace PharmacyAttendance.Application.Common.Interfaces;

public interface IBranchService
{
    Task<Result<BranchDto>> CreateAsync(CreateBranchRequest request, CancellationToken ct);
    Task<Result<IReadOnlyList<BranchDto>>> ListAsync(CancellationToken ct);
    Task<Result<BranchDto>> GetByIdAsync(Guid branchId, CancellationToken ct);
    Task<Result<BranchDto>> UpdateAsync(Guid branchId, UpdateBranchRequest request, CancellationToken ct);
    Task<Result> DeactivateAsync(Guid branchId, CancellationToken ct);
}
