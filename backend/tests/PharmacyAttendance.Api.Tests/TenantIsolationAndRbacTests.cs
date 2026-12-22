using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using PharmacyAttendance.Application.Features.Auth;
using PharmacyAttendance.Application.Features.Branches;
using PharmacyAttendance.Application.Features.Employees;

namespace PharmacyAttendance.Api.Tests;

/// <summary>
/// TC-SEC-01 / NFR-SEC-003 / DI-3: every resource query is scoped by organization_id,
/// so a caller from one organization never sees or mutates another organization's
/// data, and RBAC policies block roles outside the ones SRS §10.2 grants per endpoint.
/// Each test gets its own <see cref="ApiTestFactory"/> (fresh in-memory SQLite db) so
/// SRS's system-wide-unique mobile number rule can't collide across tests.
/// </summary>
public sealed class TenantIsolationAndRbacTests
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    [Fact]
    public async Task TC_SEC_01_OwnerFromOrgA_GetsBranchFromOrgB_Returns404()
    {
        await using var factory = new ApiTestFactory();
        await factory.InitializeDatabaseAsync();
        using var client = factory.CreateClient();

        var ownerA = await RegisterOwnerAsync(client, "Org A Pharmacy", "+201000000001", "Passw0rd!");
        var ownerB = await RegisterOwnerAsync(client, "Org B Pharmacy", "+201000000002", "Passw0rd!");

        var branchB1 = await CreateBranchAsync(client, ownerB.AccessToken, "Branch B1");

        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/branches/{branchB1.Id}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", ownerA.AccessToken);
        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Owner_GetsOwnOrgBranch_Returns200()
    {
        await using var factory = new ApiTestFactory();
        await factory.InitializeDatabaseAsync();
        using var client = factory.CreateClient();

        var owner = await RegisterOwnerAsync(client, "Org A Pharmacy", "+201000000003", "Passw0rd!");
        var branch = await CreateBranchAsync(client, owner.AccessToken, "Branch A1");

        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/branches/{branch.Id}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", owner.AccessToken);
        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var dto = await response.Content.ReadFromJsonAsync<BranchDto>(JsonOptions);
        Assert.Equal(branch.Id, dto!.Id);
    }

    [Fact]
    public async Task TenantIsolation_BranchList_NeverIncludesOtherOrganizationsBranches()
    {
        await using var factory = new ApiTestFactory();
        await factory.InitializeDatabaseAsync();
        using var client = factory.CreateClient();

        var ownerA = await RegisterOwnerAsync(client, "Org A Pharmacy", "+201000000004", "Passw0rd!");
        var ownerB = await RegisterOwnerAsync(client, "Org B Pharmacy", "+201000000005", "Passw0rd!");

        await CreateBranchAsync(client, ownerA.AccessToken, "Org A Branch");
        await CreateBranchAsync(client, ownerB.AccessToken, "Org B Branch");

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/branches");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", ownerA.AccessToken);
        var response = await client.SendAsync(request);

        response.EnsureSuccessStatusCode();
        var branches = await response.Content.ReadFromJsonAsync<List<BranchDto>>(JsonOptions);
        Assert.Single(branches!);
        Assert.Equal("Org A Branch", branches![0].Name);
    }

    [Fact]
    public async Task TenantIsolation_ResetDeviceOnOtherOrganizationsEmployee_Returns404()
    {
        await using var factory = new ApiTestFactory();
        await factory.InitializeDatabaseAsync();
        using var client = factory.CreateClient();

        var ownerA = await RegisterOwnerAsync(client, "Org A Pharmacy", "+201000000006", "Passw0rd!");
        var ownerB = await RegisterOwnerAsync(client, "Org B Pharmacy", "+201000000007", "Passw0rd!");

        var branchA = await CreateBranchAsync(client, ownerA.AccessToken, "Org A Branch");
        var employeeA = await CreateEmployeeAsync(client, ownerA.AccessToken, "Employee A", "+201000000008", "Employee", [branchA.Id]);

        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/employees/{employeeA.EmployeeId}/reset-device");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", ownerB.AccessToken);
        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Rbac_EmployeeRole_CreatingBranch_Returns403()
    {
        await using var factory = new ApiTestFactory();
        await factory.InitializeDatabaseAsync();
        using var client = factory.CreateClient();

        var owner = await RegisterOwnerAsync(client, "Org A Pharmacy", "+201000000009", "Passw0rd!");
        var branch = await CreateBranchAsync(client, owner.AccessToken, "Org A Branch");
        var invite = await CreateEmployeeAsync(client, owner.AccessToken, "Employee A", "+201000000010", "Employee", [branch.Id]);
        var employee = await ActivateAsync(client, "+201000000010", invite.InviteCode, "Passw0rd!");

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/branches");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", employee.AccessToken);
        request.Content = JsonContent.Create(new CreateBranchRequest("Unauthorized Branch", null, 30.0m, 31.0m, 100));
        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Rbac_ManagerRole_CreatingBranch_Returns403()
    {
        await using var factory = new ApiTestFactory();
        await factory.InitializeDatabaseAsync();
        using var client = factory.CreateClient();

        var owner = await RegisterOwnerAsync(client, "Org A Pharmacy", "+201000000011", "Passw0rd!");
        var branch = await CreateBranchAsync(client, owner.AccessToken, "Org A Branch");
        var invite = await CreateEmployeeAsync(client, owner.AccessToken, "Manager A", "+201000000012", "Manager", [branch.Id]);
        var manager = await ActivateAsync(client, "+201000000012", invite.InviteCode, "Passw0rd!");

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/branches");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", manager.AccessToken);
        request.Content = JsonContent.Create(new CreateBranchRequest("Unauthorized Branch", null, 30.0m, 31.0m, 100));
        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Rbac_UnauthenticatedCaller_ListingBranches_Returns401()
    {
        await using var factory = new ApiTestFactory();
        await factory.InitializeDatabaseAsync();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/v1/branches");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private static async Task<AuthResponse> RegisterOwnerAsync(HttpClient client, string orgName, string mobile, string password)
    {
        var response = await client.PostAsJsonAsync("/api/v1/auth/owner/register",
            new RegisterOwnerRequest("Owner " + orgName, mobile, password, orgName, "Africa/Cairo"));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions))!;
    }

    private static async Task<AuthResponse> ActivateAsync(HttpClient client, string mobile, string code, string password)
    {
        var response = await client.PostAsJsonAsync("/api/v1/auth/activate",
            new ActivateInviteRequest(mobile, code, password, "device-fingerprint-1", "android"));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions))!;
    }

    private static async Task<BranchDto> CreateBranchAsync(HttpClient client, string accessToken, string name)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/branches");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        request.Content = JsonContent.Create(new CreateBranchRequest(name, null, 30.0m, 31.0m, 100));
        var response = await client.SendAsync(request);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<BranchDto>(JsonOptions))!;
    }

    private static async Task<InviteCodeResponse> CreateEmployeeAsync(HttpClient client, string accessToken, string fullName, string mobile, string role, Guid[] branchIds)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/employees");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        request.Content = JsonContent.Create(new CreateEmployeeRequest(fullName, mobile, null, role, branchIds, null));
        var response = await client.SendAsync(request);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<InviteCodeResponse>(JsonOptions))!;
    }
}
