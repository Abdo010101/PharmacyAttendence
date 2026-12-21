using System.Net;
using System.Net.Http.Json;
using PharmacyAttendance.Application.Features.Branches;

namespace PharmacyAttendance.Api.Tests;

// NFR-SEC-003 (docs/SRS.md §9): RBAC enforced on every endpoint - Owner-only,
// Manager-or-Owner and employee-role policies must reject out-of-scope callers.
public sealed class RbacTests(TestWebApplicationFactory factory) : IClassFixture<TestWebApplicationFactory>
{
    [Fact]
    public async Task ManagerCannotCreateBranch_OwnerOnlyPolicy()
    {
        var client = factory.CreateClient();
        var owner = await TestAuthHelper.RegisterOwnerAsync(client, "Org H Pharmacy", TestAuthHelper.NextMobile());
        var branch = await TestAuthHelper.CreateBranchAsync(client, owner.AccessToken, "Branch H1");
        var managerMobile = TestAuthHelper.NextMobile();
        var inviteManager = await TestAuthHelper.CreateEmployeeAsync(client, owner.AccessToken, managerMobile, "Manager", [branch.Id]);
        var manager = await TestAuthHelper.ActivateAsync(client, managerMobile, inviteManager.InviteCode);

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/branches")
        {
            Content = JsonContent.Create(new CreateBranchRequest("Branch H2", null, 30.0m, 31.0m, 100))
        }.Authorized(manager.AccessToken);
        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task EmployeeCannotCreateBranch_ManagerOrOwnerDenied()
    {
        var client = factory.CreateClient();
        var owner = await TestAuthHelper.RegisterOwnerAsync(client, "Org I Pharmacy", TestAuthHelper.NextMobile());
        var branch = await TestAuthHelper.CreateBranchAsync(client, owner.AccessToken, "Branch I1");
        var employeeMobile = TestAuthHelper.NextMobile();
        var inviteEmployee = await TestAuthHelper.CreateEmployeeAsync(client, owner.AccessToken, employeeMobile, "Employee", [branch.Id]);
        var employee = await TestAuthHelper.ActivateAsync(client, employeeMobile, inviteEmployee.InviteCode);

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/branches")
        {
            Content = JsonContent.Create(new CreateBranchRequest("Branch I2", null, 30.0m, 31.0m, 100))
        }.Authorized(employee.AccessToken);
        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task EmployeeCannotCreateEmployees_ManagerOrOwnerPolicy()
    {
        var client = factory.CreateClient();
        var owner = await TestAuthHelper.RegisterOwnerAsync(client, "Org J Pharmacy", TestAuthHelper.NextMobile());
        var branch = await TestAuthHelper.CreateBranchAsync(client, owner.AccessToken, "Branch J1");
        var employeeMobile = TestAuthHelper.NextMobile();
        var inviteEmployee = await TestAuthHelper.CreateEmployeeAsync(client, owner.AccessToken, employeeMobile, "Employee", [branch.Id]);
        var employee = await TestAuthHelper.ActivateAsync(client, employeeMobile, inviteEmployee.InviteCode);

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/employees")
        {
            Content = JsonContent.Create(new PharmacyAttendance.Application.Features.Employees.CreateEmployeeRequest(
                "Another Employee", TestAuthHelper.NextMobile(), null, "Employee", [branch.Id], null))
        }.Authorized(employee.AccessToken);
        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task ManagerCannotCreateAnotherManager_ServiceLevelForbidden()
    {
        var client = factory.CreateClient();
        var owner = await TestAuthHelper.RegisterOwnerAsync(client, "Org K Pharmacy", TestAuthHelper.NextMobile());
        var branch = await TestAuthHelper.CreateBranchAsync(client, owner.AccessToken, "Branch K1");
        var managerMobile = TestAuthHelper.NextMobile();
        var inviteManager = await TestAuthHelper.CreateEmployeeAsync(client, owner.AccessToken, managerMobile, "Manager", [branch.Id]);
        var manager = await TestAuthHelper.ActivateAsync(client, managerMobile, inviteManager.InviteCode);

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/employees")
        {
            Content = JsonContent.Create(new PharmacyAttendance.Application.Features.Employees.CreateEmployeeRequest(
                "Another Manager", TestAuthHelper.NextMobile(), null, "Manager", [branch.Id], null))
        }.Authorized(manager.AccessToken);
        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task OwnerCanCreateBranchAndManager()
    {
        var client = factory.CreateClient();
        var owner = await TestAuthHelper.RegisterOwnerAsync(client, "Org L Pharmacy", TestAuthHelper.NextMobile());
        var branch = await TestAuthHelper.CreateBranchAsync(client, owner.AccessToken, "Branch L1");
        var inviteManager = await TestAuthHelper.CreateEmployeeAsync(client, owner.AccessToken, TestAuthHelper.NextMobile(), "Manager", [branch.Id]);

        Assert.NotEqual(Guid.Empty, inviteManager.EmployeeId);
    }
}
