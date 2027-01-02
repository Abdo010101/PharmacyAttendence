using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Threading;
using PharmacyAttendance.Application.Features.Auth;
using PharmacyAttendance.Application.Features.Branches;
using PharmacyAttendance.Application.Features.Employees;

namespace PharmacyAttendance.Api.Tests;

/// <summary>
/// TC-SEC-01 / NFR-SEC-003: RBAC and tenant isolation must be enforced on every endpoint.
/// "User from org A gets 404 on every resource of org B. Manager gets 403 outside their role."
/// Runs against the real Api host (Testing environment, SQLite in-memory) - no external infra.
/// </summary>
public sealed class TenantRbacIsolationTests : IClassFixture<CustomWebApplicationFactory>
{
    private static int _mobileSeq;
    private readonly CustomWebApplicationFactory _factory;

    public TenantRbacIsolationTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private static string NextMobile() => $"010{Interlocked.Increment(ref _mobileSeq):D8}";

    private HttpClient CreateClient() => _factory.CreateClient();

    private static void Authorize(HttpClient client, string accessToken) =>
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

    private async Task<AuthResponse> RegisterOwnerAsync(HttpClient client, string orgName)
    {
        var request = new RegisterOwnerRequest("Owner " + orgName, NextMobile(), "Passw0rd1", orgName, null);
        var response = await client.PostAsJsonAsync("/api/v1/auth/owner/register", request);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<AuthResponse>())!;
    }

    private async Task<BranchDto> CreateBranchAsync(HttpClient ownerClient, string name)
    {
        var request = new CreateBranchRequest(name, "Address", 30.0444m, 31.2357m, 100);
        var response = await ownerClient.PostAsJsonAsync("/api/v1/branches", request);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<BranchDto>())!;
    }

    private async Task<AuthResponse> ActivateAsync(HttpClient client, string mobile, string inviteCode)
    {
        var request = new ActivateInviteRequest(mobile, inviteCode, "Passw0rd1", "fingerprint-" + mobile, "android");
        var response = await client.PostAsJsonAsync("/api/v1/auth/activate", request);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<AuthResponse>())!;
    }

    [Fact]
    public async Task TC_SEC_01_OwnerA_GetBranch_OfOrgB_Returns404()
    {
        var ownerA = await RegisterOwnerAsync(CreateClient(), "Org A " + NextMobile());
        var ownerBClient = CreateClient();
        var ownerB = await RegisterOwnerAsync(ownerBClient, "Org B " + NextMobile());

        var ownerAClient = CreateClient();
        Authorize(ownerAClient, ownerA.AccessToken);
        var branchOfOrgA = await CreateBranchAsync(ownerAClient, "Branch B1");

        Authorize(ownerBClient, ownerB.AccessToken);
        var response = await ownerBClient.GetAsync($"/api/v1/branches/{branchOfOrgA.Id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task NFR_SEC_003_OrgB_BranchList_NeverContainsOrgABranches()
    {
        var ownerAClient = CreateClient();
        var ownerA = await RegisterOwnerAsync(ownerAClient, "Org A List " + NextMobile());
        Authorize(ownerAClient, ownerA.AccessToken);
        await CreateBranchAsync(ownerAClient, "Org A Branch");

        var ownerBClient = CreateClient();
        var ownerB = await RegisterOwnerAsync(ownerBClient, "Org B List " + NextMobile());
        Authorize(ownerBClient, ownerB.AccessToken);
        await CreateBranchAsync(ownerBClient, "Org B Branch");

        var response = await ownerBClient.GetAsync("/api/v1/branches");
        response.EnsureSuccessStatusCode();
        var branches = await response.Content.ReadFromJsonAsync<List<BranchDto>>();

        Assert.NotNull(branches);
        Assert.Single(branches!);
        Assert.Equal("Org B Branch", branches![0].Name);
    }

    [Fact]
    public async Task NFR_SEC_003_OrgB_ResetDevice_OnOrgAEmployee_Returns404()
    {
        var ownerAClient = CreateClient();
        var ownerA = await RegisterOwnerAsync(ownerAClient, "Org A Reset " + NextMobile());
        Authorize(ownerAClient, ownerA.AccessToken);
        var branch = await CreateBranchAsync(ownerAClient, "Branch");
        var inviteRequest = new CreateEmployeeRequest("Employee", NextMobile(), null, "Employee", [branch.Id], null);
        var inviteResponse = await ownerAClient.PostAsJsonAsync("/api/v1/employees", inviteRequest);
        inviteResponse.EnsureSuccessStatusCode();
        var invite = (await inviteResponse.Content.ReadFromJsonAsync<InviteCodeResponse>())!;

        var ownerBClient = CreateClient();
        var ownerB = await RegisterOwnerAsync(ownerBClient, "Org B Reset " + NextMobile());
        Authorize(ownerBClient, ownerB.AccessToken);

        var response = await ownerBClient.PostAsync($"/api/v1/employees/{invite.EmployeeId}/reset-device", null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task RBAC_Employee_CannotCreateBranch_Returns403()
    {
        var ownerClient = CreateClient();
        var owner = await RegisterOwnerAsync(ownerClient, "Org Employee RBAC " + NextMobile());
        Authorize(ownerClient, owner.AccessToken);
        var branch = await CreateBranchAsync(ownerClient, "Branch");

        var employeeMobile = NextMobile();
        var inviteRequest = new CreateEmployeeRequest("Employee", employeeMobile, null, "Employee", [branch.Id], null);
        var inviteResponse = await ownerClient.PostAsJsonAsync("/api/v1/employees", inviteRequest);
        inviteResponse.EnsureSuccessStatusCode();
        var invite = (await inviteResponse.Content.ReadFromJsonAsync<InviteCodeResponse>())!;

        var employeeClient = CreateClient();
        var employeeAuth = await ActivateAsync(employeeClient, employeeMobile, invite.InviteCode);
        Authorize(employeeClient, employeeAuth.AccessToken);

        var createBranchResponse = await employeeClient.PostAsJsonAsync(
            "/api/v1/branches", new CreateBranchRequest("Illegal Branch", null, 1, 1, 100));
        var listBranchesResponse = await employeeClient.GetAsync("/api/v1/branches");
        var createEmployeeResponse = await employeeClient.PostAsJsonAsync(
            "/api/v1/employees", new CreateEmployeeRequest("X", NextMobile(), null, "Employee", [branch.Id], null));

        Assert.Equal(HttpStatusCode.Forbidden, createBranchResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, listBranchesResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, createEmployeeResponse.StatusCode);
    }

    [Fact]
    public async Task RBAC_Manager_CannotInviteAnotherManager_Returns403()
    {
        var ownerClient = CreateClient();
        var owner = await RegisterOwnerAsync(ownerClient, "Org Manager RBAC " + NextMobile());
        Authorize(ownerClient, owner.AccessToken);
        var branch = await CreateBranchAsync(ownerClient, "Branch");

        var managerMobile = NextMobile();
        var inviteManagerRequest = new CreateEmployeeRequest("Manager", managerMobile, null, "Manager", [branch.Id], [branch.Id]);
        var inviteManagerResponse = await ownerClient.PostAsJsonAsync("/api/v1/employees", inviteManagerRequest);
        inviteManagerResponse.EnsureSuccessStatusCode();
        var managerInvite = (await inviteManagerResponse.Content.ReadFromJsonAsync<InviteCodeResponse>())!;

        var managerClient = CreateClient();
        var managerAuth = await ActivateAsync(managerClient, managerMobile, managerInvite.InviteCode);
        Authorize(managerClient, managerAuth.AccessToken);

        var secondManagerRequest = new CreateEmployeeRequest("Manager2", NextMobile(), null, "Manager", [branch.Id], [branch.Id]);
        var response = await managerClient.PostAsJsonAsync("/api/v1/employees", secondManagerRequest);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Unauthenticated_Request_Returns401()
    {
        var response = await CreateClient().GetAsync("/api/v1/branches");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
