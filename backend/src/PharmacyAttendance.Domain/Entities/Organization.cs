using PharmacyAttendance.Domain.Common;

namespace PharmacyAttendance.Domain.Entities;

public sealed class Organization : AuditableEntity
{
    public required string Name { get; set; }
    public required string Timezone { get; set; }
    public string Status { get; set; } = "Active";

    public OrganizationSettings? Settings { get; set; }
    public ICollection<User> Users { get; set; } = [];
    public ICollection<Branch> Branches { get; set; } = [];
}
