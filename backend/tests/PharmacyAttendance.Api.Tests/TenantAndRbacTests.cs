using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using PharmacyAttendance.Application.Features.Auth;
using PharmacyAttendance.Application.Features.Branches;
using PharmacyAttendance.Application.Features.Employees;

namespace PharmacyAttendance.Api.Tests;

/// <summary>
/// TC-SEC-01: RBAC and tenant-isolation checks (NFR-SEC-003, DI-3) exercised through the real HTTP
/// pipeline against an in-memory SQLite database. Each test uses its own randomized mobile numbers
/// so independent test cases can share one factory-backed database safely.
/// </summary>
public sealed class TenantAndRbacTests : IClassFixture<PharmacyAttendanceWebApplicationFactory>
{
    private readonly PharmacyAttendanceWebApplicationFactory _factory;

    public TenantAndRbacTests(PharmacyAttendanceWebApplicationFactory factory)
    {
        _factory = factory;
        _factory.EnsureDatabaseCreated();
    }

    [Fact]
    public async Task Owner_cannot_see_branches_created_by_another_organization()
    {
        using var client = _factory.CreateClient();

        var orgAOwner = await RegisterOwnerAsync(client, "Org A Pharmacy");
        await CreateBranchAsync(client, orgAOwner.AccessToken, "Org A Branch");

        var orgBOwner = await RegisterOwnerAsync(client, "Org B Pharmacy");
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/branches");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", orgBOwner.AccessToken);
        using var response = await client.SendAsync(request);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var branches = await response.Content.ReadFromJsonAsync<List<BranchDto>>();
        Assert.NotNull(branches);
        Assert.Empty(branches!);
    }

    [Fact]
    public async Task Employee_role_is_forbidden_from_creating_a_branch()
    {
        using var client = _factory.CreateClient();

        var owner = await RegisterOwnerAsync(client, "Org Employee Rbac");
        var branch = await CreateBranchAsync(client, owner.AccessToken, "Main Branch");
        var employeeAuth = await InviteAndActivateAsync(client, owner.AccessToken, "Employee", [branch.Id]);

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/branches");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", employeeAuth.AccessToken);
        request.Content = JsonContent.Create(new CreateBranchRequest("Unauthorized Branch", null, 30.0m, 31.0m, 100));
        using var response = await client.SendAsync(request);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Manager_role_is_forbidden_from_creating_a_branch_but_can_list_own_org_branches()
    {
        using var client = _factory.CreateClient();

        var owner = await RegisterOwnerAsync(client, "Org Manager Rbac");
        var branch = await CreateBranchAsync(client, owner.AccessToken, "Manager Org Branch");
        var managerAuth = await InviteAndActivateAsync(client, owner.AccessToken, "Manager", [branch.Id]);

        using var createRequest = new HttpRequestMessage(HttpMethod.Post, "/api/v1/branches");
        createRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", managerAuth.AccessToken);
        createRequest.Content = JsonContent.Create(new CreateBranchRequest("Manager Created Branch", null, 30.0m, 31.0m, 100));
        using var createResponse = await client.SendAsync(createRequest);
        createResponse.StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        using var listRequest = new HttpRequestMessage(HttpMethod.Get, "/api/v1/branches");
        listRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", managerAuth.AccessToken);
        using var listResponse = await client.SendAsync(listRequest);
        listResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var branches = await listResponse.Content.ReadFromJsonAsync<List<BranchDto>>();
        Assert.NotNull(branches);
        Assert.Contains(branches!, b => b.Id == branch.Id);
    }

    [Fact]
    public async Task Employee_invite_referencing_another_organizations_branch_is_rejected_as_not_found()
    {
        using var client = _factory.CreateClient();

        var ownerA = await RegisterOwnerAsync(client, "Org A Cross Tenant");
        var ownerB = await RegisterOwnerAsync(client, "Org B Cross Tenant");
        var branchB = await CreateBranchAsync(client, ownerB.AccessToken, "Org B Branch");

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/employees");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", ownerA.AccessToken);
        request.Content = JsonContent.Create(new CreateEmployeeRequest(
            "Cross Tenant Employee", RandomMobile(), null, "Employee", [branchB.Id], null));
        using var response = await client.SendAsync(request);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Protected_endpoint_rejects_requests_without_a_bearer_token()
    {
        using var client = _factory.CreateClient();

        using var response = await client.GetAsync("/api/v1/branches");

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    private static async Task<AuthResponse> RegisterOwnerAsync(HttpClient client, string organizationName)
    {
        var request = new RegisterOwnerRequest("Owner " + organizationName, RandomMobile(), "P@ssw0rd1", organizationName, null);
        using var response = await client.PostAsJsonAsync("/api/v1/auth/owner/register", request);
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        return (await response.Content.ReadFromJsonAsync<AuthResponse>())!;
    }

    private static async Task<BranchDto> CreateBranchAsync(HttpClient client, string ownerAccessToken, string name)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/branches");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", ownerAccessToken);
        request.Content = JsonContent.Create(new CreateBranchRequest(name, null, 30.0m, 31.0m, 100));
        using var response = await client.SendAsync(request);
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        return (await response.Content.ReadFromJsonAsync<BranchDto>())!;
    }

    private static async Task<AuthResponse> InviteAndActivateAsync(HttpClient client, string ownerAccessToken, string role, Guid[] branchIds)
    {
        var mobile = RandomMobile();

        using var inviteRequest = new HttpRequestMessage(HttpMethod.Post, "/api/v1/employees");
        inviteRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", ownerAccessToken);
        inviteRequest.Content = JsonContent.Create(new CreateEmployeeRequest("Invitee " + role, mobile, null, role, branchIds, null));
        using var inviteResponse = await client.SendAsync(inviteRequest);
        inviteResponse.StatusCode.ShouldBe(HttpStatusCode.Created);
        var invite = (await inviteResponse.Content.ReadFromJsonAsync<InviteCodeResponse>())!;

        var activateRequest = new ActivateInviteRequest(mobile, invite.InviteCode, "P@ssw0rd1", "device-fingerprint-" + Guid.NewGuid(), "android");
        using var activateResponse = await client.PostAsJsonAsync("/api/v1/auth/activate", activateRequest);
        activateResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (await activateResponse.Content.ReadFromJsonAsync<AuthResponse>())!;
    }

    private static string RandomMobile() => "+2010" + Random.Shared.Next(10_000_000, 99_999_999);
}

internal static class HttpStatusCodeAssertExtensions
{
    public static void ShouldBe(this HttpStatusCode actual, HttpStatusCode expected) =>
        Assert.Equal(expected, actual);
}
