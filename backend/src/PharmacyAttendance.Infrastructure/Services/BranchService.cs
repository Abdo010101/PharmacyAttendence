using Microsoft.EntityFrameworkCore;
using PharmacyAttendance.Application.Common.Interfaces;
using PharmacyAttendance.Application.Features.Branches;
using PharmacyAttendance.Domain.Common;
using PharmacyAttendance.Domain.Entities;
using PharmacyAttendance.Domain.Enums;
using PharmacyAttendance.Infrastructure.Persistence;

namespace PharmacyAttendance.Infrastructure.Services;

public sealed class BranchService(AppDbContext db, ICurrentUser currentUser, IDateTimeProvider clock) : IBranchService
{
    public async Task<Result<BranchDto>> CreateAsync(CreateBranchRequest request, CancellationToken ct)
    {
        if (currentUser.OrganizationId is null)
            return Result.Failure<BranchDto>(new Error("FORBIDDEN", "مش مسموحلك تعمل ده."));

        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Length > 60)
            return Result.Failure<BranchDto>(new Error("VALIDATION_ERROR", "Invalid branch name."));

        if (request.RadiusM < 50 || request.RadiusM > 500)
            return Result.Failure<BranchDto>(new Error("VALIDATION_ERROR", "Radius must be between 50 and 500."));

        var now = clock.UtcNow;
        var branch = new Branch
        {
            OrganizationId = currentUser.OrganizationId.Value,
            Name = request.Name.Trim(),
            Address = request.Address?.Trim(),
            Lat = request.Lat,
            Lng = request.Lng,
            RadiusM = request.RadiusM,
            Status = BranchStatus.Active,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };

        db.Branches.Add(branch);
        await db.SaveChangesAsync(ct);
        return Result.Success(ToDto(branch));
    }

    public async Task<Result<IReadOnlyList<BranchDto>>> ListAsync(CancellationToken ct)
    {
        if (currentUser.OrganizationId is null)
            return Result.Failure<IReadOnlyList<BranchDto>>(new Error("FORBIDDEN", "مش مسموحلك تعمل ده."));

        var items = await db.Branches.AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new BranchDto(x.Id, x.Name, x.Address, x.Lat, x.Lng, x.RadiusM, x.Status.ToString()))
            .ToListAsync(ct);

        return Result.Success<IReadOnlyList<BranchDto>>(items);
    }

    public async Task<Result<BranchDto>> GetByIdAsync(Guid id, CancellationToken ct)
    {
        if (currentUser.OrganizationId is null)
            return Result.Failure<BranchDto>(new Error("FORBIDDEN", "مش مسموحلك تعمل ده."));

        // Tenant isolation (NFR-SEC-003, TC-SEC-01): the global EF query filter already
        // scopes this to the caller's organization, so a branch from another org is
        // indistinguishable from a missing one and must surface as 404, not 403.
        var branch = await db.Branches.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (branch is null)
            return Result.Failure<BranchDto>(new Error("NOT_FOUND", "مش لاقيين البيانات دي."));

        return Result.Success(ToDto(branch));
    }

    private static BranchDto ToDto(Branch b) => new(b.Id, b.Name, b.Address, b.Lat, b.Lng, b.RadiusM, b.Status.ToString());
}
