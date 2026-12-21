using System.Net;
using System.Net.Http.Json;

namespace PharmacyAttendance.Api.Tests;

// TC-SEC-01 (docs/SRS.md §16): owner A of org A must get 404 when
// addressing a resource that belongs to org B. NFR-SEC-003: RBAC + tenant
// isolation enforced on every endpoint.
public sealed class TenantIsolationTests(TestWebApplicationFactory factory) : IClassFixture<TestWebApplicationFactory>
{
    [Fact]
    public async Task TC_SEC_01_OwnerA_Gets404_ForBranchOwnedByOrgB()
    {
        var client = factory.CreateClient();

        var ownerA = await TestAuthHelper.RegisterOwnerAsync(client, "Org A Pharmacy", TestAuthHelper.NextMobile());
        var ownerB = await TestAuthHelper.RegisterOwnerAsync(client, "Org B Pharmacy", TestAuthHelper.NextMobile());
        var branchB1 = await TestAuthHelper.CreateBranchAsync(client, ownerB.AccessToken);

        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/branches/{branchB1.Id}")
            .Authorized(ownerA.AccessToken);
        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task OwnerCanReadTheirOwnBranch()
    {
        var client = factory.CreateClient();

        var owner = await TestAuthHelper.RegisterOwnerAsync(client, "Org C Pharmacy", TestAuthHelper.NextMobile());
        var branch = await TestAuthHelper.CreateBranchAsync(client, owner.AccessToken, "Branch C1");

        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/branches/{branch.Id}")
            .Authorized(owner.AccessToken);
        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var dto = await response.Content.ReadFromJsonAsync<PharmacyAttendance.Application.Features.Branches.BranchDto>(TestAuthHelper.JsonOptions);
        Assert.Equal(branch.Id, dto!.Id);
    }

    [Fact]
    public async Task BranchList_NeverLeaksAnotherOrganizations_Branches()
    {
        var client = factory.CreateClient();

        var ownerD = await TestAuthHelper.RegisterOwnerAsync(client, "Org D Pharmacy", TestAuthHelper.NextMobile());
        var ownerE = await TestAuthHelper.RegisterOwnerAsync(client, "Org E Pharmacy", TestAuthHelper.NextMobile());
        await TestAuthHelper.CreateBranchAsync(client, ownerE.AccessToken, "Branch E1");

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/branches").Authorized(ownerD.AccessToken);
        var response = await client.SendAsync(request);

        response.EnsureSuccessStatusCode();
        var branches = await response.Content.ReadFromJsonAsync<List<PharmacyAttendance.Application.Features.Branches.BranchDto>>(TestAuthHelper.JsonOptions);
        Assert.Empty(branches!);
    }

    [Fact]
    public async Task ManagerCannotResetDevice_ForEmployeeInAnotherOrganization()
    {
        var client = factory.CreateClient();

        var ownerF = await TestAuthHelper.RegisterOwnerAsync(client, "Org F Pharmacy", TestAuthHelper.NextMobile());
        var ownerG = await TestAuthHelper.RegisterOwnerAsync(client, "Org G Pharmacy", TestAuthHelper.NextMobile());

        var branchG1 = await TestAuthHelper.CreateBranchAsync(client, ownerG.AccessToken, "Branch G1");
        var inviteG = await TestAuthHelper.CreateEmployeeAsync(client, ownerG.AccessToken, TestAuthHelper.NextMobile(), "Employee", [branchG1.Id]);

        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/employees/{inviteG.EmployeeId}/reset-device")
            .Authorized(ownerF.AccessToken);
        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
