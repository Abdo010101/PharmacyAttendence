using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Threading;
using PharmacyAttendance.Api.Tests.Infrastructure;
using PharmacyAttendance.Application.Features.Auth;
using PharmacyAttendance.Application.Features.Branches;
using PharmacyAttendance.Application.Features.Employees;

namespace PharmacyAttendance.Api.Tests.Security;

/// <summary>
/// TC-SEC-01 style RBAC / tenant isolation tests (NFR-SEC-003, DI-3):
/// every endpoint must enforce RBAC and scope data by organization_id on the server.
/// Runs against an in-memory SQLite database with Hangfire disabled (see ApiTestFactory) -
/// no external Postgres/Hangfire dependency required.
/// </summary>
public sealed class TenantIsolationAndRbacTests : IClassFixture<ApiTestFactory>
{
    private static int _mobileCounter;
    private readonly ApiTestFactory _factory;

    public TenantIsolationAndRbacTests(ApiTestFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task RegisterOwner_Then_Login_Succeeds()
    {
        var client = _factory.CreateClient();
        var mobile = NextMobile();

        var register = await client.PostAsJsonAsync("/api/v1/auth/owner/register",
            new RegisterOwnerRequest("Test Owner", mobile, "Passw0rd!", "Org " + mobile, null));
        Assert.Equal(HttpStatusCode.Created, register.StatusCode);

        var login = await client.PostAsJsonAsync("/api/v1/auth/login",
            new LoginRequest(mobile, "Passw0rd!", null, null));
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        var auth = await login.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(auth);
        Assert.Equal("Owner", auth!.User.Role);
    }

    [Fact]
    public async Task Unauthenticated_Request_To_Protected_Endpoint_Returns401()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/v1/branches");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task OwnerA_Cannot_See_OrgB_Branches_In_List_TenantIsolation()
    {
        var client = _factory.CreateClient();

        var ownerA = await RegisterOwnerAsync(client);
        var ownerB = await RegisterOwnerAsync(client);

        await CreateBranchAsync(client, ownerA.AccessToken, "A-Branch");
        var branchB = await CreateBranchAsync(client, ownerB.AccessToken, "B-Branch");

        var listRequest = new HttpRequestMessage(HttpMethod.Get, "/api/v1/branches");
        listRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", ownerA.AccessToken);
        var listResponse = await client.SendAsync(listRequest);

        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        var branches = await listResponse.Content.ReadFromJsonAsync<List<BranchDto>>();

        Assert.NotNull(branches);
        Assert.DoesNotContain(branches!, b => b.Id == branchB.Id);
        Assert.All(branches!, b => Assert.NotEqual(branchB.Id, b.Id));
    }

    [Fact]
    public async Task OwnerA_ResetDevice_On_OrgB_Employee_Returns404_TenantIsolation()
    {
        var client = _factory.CreateClient();

        var ownerA = await RegisterOwnerAsync(client);
        var ownerB = await RegisterOwnerAsync(client);
        var branchB = await CreateBranchAsync(client, ownerB.AccessToken, "B-Branch");
        var employeeB = await CreateEmployeeAsync(client, ownerB.AccessToken, "Employee", [branchB.Id]);

        var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/employees/{employeeB.EmployeeId}/reset-device");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", ownerA.AccessToken);
        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Manager_Cannot_Create_Branch_Rbac_Forbidden()
    {
        var client = _factory.CreateClient();

        var owner = await RegisterOwnerAsync(client);
        var branch = await CreateBranchAsync(client, owner.AccessToken, "Main Branch");
        var invite = await CreateEmployeeAsync(client, owner.AccessToken, "Manager", [branch.Id]);
        var manager = await ActivateInviteAsync(client, invite);

        var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/branches");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", manager.AccessToken);
        request.Content = JsonContent.Create(new CreateBranchRequest("Other Branch", null, 30.0m, 31.0m, 100));
        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    private static string NextMobile()
    {
        var n = Interlocked.Increment(ref _mobileCounter);
        return $"010{n:D8}";
    }

    private sealed record EmployeeInvite(Guid EmployeeId, string InviteCode, string Mobile, string Role);

    private static async Task<AuthResponse> RegisterOwnerAsync(HttpClient client)
    {
        var mobile = NextMobile();
        var response = await client.PostAsJsonAsync("/api/v1/auth/owner/register",
            new RegisterOwnerRequest("Owner " + mobile, mobile, "Passw0rd!", "Org " + mobile, null));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<AuthResponse>())!;
    }

    private static async Task<BranchDto> CreateBranchAsync(HttpClient client, string accessToken, string name)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/branches");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        request.Content = JsonContent.Create(new CreateBranchRequest(name, null, 30.05m, 31.25m, 100));
        var response = await client.SendAsync(request);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<BranchDto>())!;
    }

    private static async Task<EmployeeInvite> CreateEmployeeAsync(HttpClient client, string ownerAccessToken, string role, Guid[] branchIds)
    {
        var mobile = NextMobile();
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/employees");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", ownerAccessToken);
        request.Content = JsonContent.Create(new CreateEmployeeRequest(role + " " + mobile, mobile, null, role, branchIds, null));
        var response = await client.SendAsync(request);
        response.EnsureSuccessStatusCode();
        var invite = (await response.Content.ReadFromJsonAsync<InviteCodeResponse>())!;
        return new EmployeeInvite(invite.EmployeeId, invite.InviteCode, mobile, role);
    }

    private static async Task<AuthResponse> ActivateInviteAsync(HttpClient client, EmployeeInvite invite)
    {
        var response = await client.PostAsJsonAsync("/api/v1/auth/activate",
            new ActivateInviteRequest(invite.Mobile, invite.InviteCode, "Passw0rd!", "device-" + invite.Mobile, "android"));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<AuthResponse>())!;
    }
}
