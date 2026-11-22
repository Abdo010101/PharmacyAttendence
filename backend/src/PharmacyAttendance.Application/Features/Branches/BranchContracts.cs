namespace PharmacyAttendance.Application.Features.Branches;

public sealed record CreateBranchRequest(string Name, string? Address, decimal Lat, decimal Lng, int RadiusM = 100);
public sealed record UpdateBranchRequest(string Name, string? Address, decimal Lat, decimal Lng, int RadiusM);
public sealed record BranchDto(Guid Id, string Name, string? Address, decimal Lat, decimal Lng, int RadiusM, string Status);
