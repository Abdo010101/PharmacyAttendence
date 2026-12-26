using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using PharmacyAttendance.Application.Features.Auth;
using PharmacyAttendance.Application.Features.Branches;
using PharmacyAttendance.Application.Features.Employees;

namespace PharmacyAttendance.Api.Tests;

// TC-SEC-01: RBAC policy enforcement and cross-tenant isolation (DI-3, NFR-SEC-003, CON-6).
public sealed class TenantAndRbacTests : IClassFixture<PharmacyAttendanceWebApplicationFactory>
{
    private static int _mobileSeq;

    private readonly PharmacyAttendanceWebApplicationFactory _factory;

    public TenantAndRbacTests(PharmacyAttendanceWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task RegisterOwner_Then_Login_Succeeds_With_OwnerRole()
    {
        var client = _factory.CreateClient();
        var owner = await RegisterOwnerAsync(client, "Org Alpha");

        Assert.Equal("Owner", owner.User.Role);
    }

    [Fact]
    public async Task OwnerOnlyPolicy_Forbids_Manager_From_Creating_Branch()
    {
        var client = _factory.CreateClient();
        var owner = await RegisterOwnerAsync(client, "Branch Policy Org");
        var branch = await CreateBranchAsync(client, owner.AccessToken, "HQ");
        var manager = await InviteAndActivateAsync(client, owner.AccessToken, "Manager", [branch.Id]);

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/branches")
        {
            Content = JsonContent.Create(new CreateBranchRequest("Branch 2", null, 30.05m, 31.23m))
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", manager.AccessToken);
        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task ManagerOrOwnerPolicy_Forbids_Employee_From_Listing_Branches()
    {
        var client = _factory.CreateClient();
        var owner = await RegisterOwnerAsync(client, "Employee Policy Org");
        var branch = await CreateBranchAsync(client, owner.AccessToken, "HQ");
        var employee = await InviteAndActivateAsync(client, owner.AccessToken, "Employee", [branch.Id]);

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/branches");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", employee.AccessToken);
        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task ManagerOrOwnerPolicy_Forbids_Manager_From_Creating_Manager_Employee()
    {
        var client = _factory.CreateClient();
        var owner = await RegisterOwnerAsync(client, "Manager Promotion Org");
        var branch = await CreateBranchAsync(client, owner.AccessToken, "HQ");
        var manager = await InviteAndActivateAsync(client, owner.AccessToken, "Manager", [branch.Id]);

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/employees")
        {
            Content = JsonContent.Create(new CreateEmployeeRequest("Another Manager", NextMobile(), null, "Manager", [branch.Id], null))
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", manager.AccessToken);
        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task TenantIsolation_Branches_List_Never_Returns_Other_Organizations_Branches()
    {
        var client = _factory.CreateClient();
        var ownerA = await RegisterOwnerAsync(client, "Tenant A");
        await CreateBranchAsync(client, ownerA.AccessToken, "Tenant A Branch");

        var ownerB = await RegisterOwnerAsync(client, "Tenant B");
        var branchesB = await ListBranchesAsync(client, ownerB.AccessToken);

        Assert.Empty(branchesB);
    }

    [Fact]
    public async Task TenantIsolation_ResetDevice_Across_Organizations_Returns_NotFound()
    {
        var client = _factory.CreateClient();

        var ownerA = await RegisterOwnerAsync(client, "Tenant Reset A");
        var branchA = await CreateBranchAsync(client, ownerA.AccessToken, "A HQ");
        var employeeA = await InviteAndActivateAsync(client, ownerA.AccessToken, "Employee", [branchA.Id]);

        var ownerB = await RegisterOwnerAsync(client, "Tenant Reset B");
        var branchB = await CreateBranchAsync(client, ownerB.AccessToken, "B HQ");
        _ = await InviteAndActivateAsync(client, ownerB.AccessToken, "Employee", [branchB.Id]);

        // Owner B tries to reset the device of an employee that belongs to Organization A.
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/employees/{employeeA.User.Id}/reset-device");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", ownerB.AccessToken);
        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task TenantIsolation_CreatingEmployee_With_OtherOrganizations_BranchId_Fails()
    {
        var client = _factory.CreateClient();

        var ownerA = await RegisterOwnerAsync(client, "Cross Branch A");
        _ = await CreateBranchAsync(client, ownerA.AccessToken, "A HQ");

        var ownerB = await RegisterOwnerAsync(client, "Cross Branch B");
        var branchB = await CreateBranchAsync(client, ownerB.AccessToken, "B HQ");

        // Owner A attempts to create an employee scoped to a branch owned by Organization B.
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/employees")
        {
            Content = JsonContent.Create(new CreateEmployeeRequest("Cross Tenant Employee", NextMobile(), null, "Employee", [branchB.Id], null))
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", ownerA.AccessToken);
        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Unauthenticated_Request_To_Protected_Endpoint_Is_Unauthorized()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync("/api/v1/branches");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private static string NextMobile()
    {
        var seq = Interlocked.Increment(ref _mobileSeq);
        return $"+2010{seq:D8}";
    }

    private static async Task<AuthResponse> RegisterOwnerAsync(HttpClient client, string orgName)
    {
        var response = await client.PostAsJsonAsync("/api/v1/auth/owner/register", new RegisterOwnerRequest(
            FullName: "Owner User",
            Mobile: NextMobile(),
            Password: "Password1",
            OrganizationName: orgName,
            Timezone: null));
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(body);
        return body!;
    }

    private static async Task<BranchDto> CreateBranchAsync(HttpClient client, string ownerAccessToken, string name)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/branches")
        {
            Content = JsonContent.Create(new CreateBranchRequest(name, null, 30.05m, 31.23m))
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", ownerAccessToken);
        var response = await client.SendAsync(request);
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<BranchDto>();
        Assert.NotNull(body);
        return body!;
    }

    private static async Task<IReadOnlyList<BranchDto>> ListBranchesAsync(HttpClient client, string accessToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/branches");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        var response = await client.SendAsync(request);
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<List<BranchDto>>();
        Assert.NotNull(body);
        return body!;
    }

    private static async Task<AuthResponse> InviteAndActivateAsync(HttpClient client, string ownerAccessToken, string role, Guid[] branchIds)
    {
        var mobile = NextMobile();
        using var inviteRequest = new HttpRequestMessage(HttpMethod.Post, "/api/v1/employees")
        {
            Content = JsonContent.Create(new CreateEmployeeRequest($"{role} User", mobile, null, role, branchIds, null))
        };
        inviteRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", ownerAccessToken);
        var inviteResponse = await client.SendAsync(inviteRequest);
        inviteResponse.EnsureSuccessStatusCode();
        var invite = await inviteResponse.Content.ReadFromJsonAsync<InviteCodeResponse>();
        Assert.NotNull(invite);

        var activateResponse = await client.PostAsJsonAsync("/api/v1/auth/activate", new ActivateInviteRequest(
            Mobile: mobile,
            Code: invite!.InviteCode,
            Password: "Password1",
            DeviceFingerprint: $"device-{Guid.NewGuid():N}",
            Platform: "android"));
        activateResponse.EnsureSuccessStatusCode();

        var body = await activateResponse.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(body);
        return body!;
    }
}
