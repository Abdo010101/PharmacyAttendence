using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using PharmacyAttendance.Api.Tests.Infrastructure;
using PharmacyAttendance.Application.Common.Interfaces;
using PharmacyAttendance.Application.Features.Branches;
using PharmacyAttendance.Infrastructure.Persistence;

namespace PharmacyAttendance.Api.Tests;

// FR-BRN-002 (branch detail/edit/deactivate) and TC-SEC-01 (§16, tenant isolation
// on GET /branches/{id}) and the RBAC policies that gate branch management.
public sealed class BranchesEndpointTests : IClassFixture<ApiWebApplicationFactory>
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    private readonly ApiWebApplicationFactory _factory;

    public BranchesEndpointTests(ApiWebApplicationFactory factory)
    {
        _factory = factory;
        _factory.EnsureDatabaseCreated();
    }

    private HttpClient CreateAuthenticatedClient(string accessToken)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return client;
    }

    [Fact]
    public async Task TC_SEC_01_OwnerOfOrgA_GetBranchOfOrgB_Returns404()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var jwt = scope.ServiceProvider.GetRequiredService<IJwtTokenService>();

        var (orgA, ownerA) = await TestDataFactory.CreateOrgWithOwnerAsync(db, "Org A " + Guid.NewGuid(), "+201000000001");
        var (orgB, _) = await TestDataFactory.CreateOrgWithOwnerAsync(db, "Org B " + Guid.NewGuid(), "+201000000002");
        var branchB1 = await TestDataFactory.CreateBranchAsync(db, orgB.Id, "Branch B1");

        var tokenA = TestDataFactory.IssueAccessToken(jwt, ownerA);
        var client = CreateAuthenticatedClient(tokenA);

        var response = await client.GetAsync($"/api/v1/branches/{branchB1.Id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ApiErrorEnvelope>(JsonOptions);
        Assert.Equal("NOT_FOUND", body!.Error.Code);
    }

    [Fact]
    public async Task FR_BRN_002_Owner_CanGetEditAndDeactivateOwnBranch()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var jwt = scope.ServiceProvider.GetRequiredService<IJwtTokenService>();

        var (org, owner) = await TestDataFactory.CreateOrgWithOwnerAsync(db, "Org " + Guid.NewGuid(), "+201000000003");
        var branch = await TestDataFactory.CreateBranchAsync(db, org.Id, "Original Name");

        var client = CreateAuthenticatedClient(TestDataFactory.IssueAccessToken(jwt, owner));

        var getResponse = await client.GetAsync($"/api/v1/branches/{branch.Id}");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        var fetched = await getResponse.Content.ReadFromJsonAsync<BranchDto>(JsonOptions);
        Assert.Equal("Original Name", fetched!.Name);

        var updateRequest = new UpdateBranchRequest("Updated Name", "New Address", 30.1m, 31.2m, 150);
        var updateResponse = await client.PatchAsJsonAsync($"/api/v1/branches/{branch.Id}", updateRequest);
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        var updated = await updateResponse.Content.ReadFromJsonAsync<BranchDto>(JsonOptions);
        Assert.Equal("Updated Name", updated!.Name);
        Assert.Equal(150, updated.RadiusM);

        var deactivateResponse = await client.PostAsync($"/api/v1/branches/{branch.Id}/deactivate", content: null);
        Assert.Equal(HttpStatusCode.NoContent, deactivateResponse.StatusCode);

        var afterDeactivate = await client.GetAsync($"/api/v1/branches/{branch.Id}");
        var afterDto = await afterDeactivate.Content.ReadFromJsonAsync<BranchDto>(JsonOptions);
        Assert.Equal("Inactive", afterDto!.Status);
    }

    [Fact]
    public async Task RBAC_Employee_CannotGetBranchDetail()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var jwt = scope.ServiceProvider.GetRequiredService<IJwtTokenService>();

        var (org, _) = await TestDataFactory.CreateOrgWithOwnerAsync(db, "Org " + Guid.NewGuid(), "+201000000004");
        var employee = await TestDataFactory.CreateEmployeeAsync(db, org.Id, "+201000000005");
        var branch = await TestDataFactory.CreateBranchAsync(db, org.Id, "Branch");

        var client = CreateAuthenticatedClient(TestDataFactory.IssueAccessToken(jwt, employee));

        var response = await client.GetAsync($"/api/v1/branches/{branch.Id}");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task RBAC_Unauthenticated_GetBranchDetail_Returns401()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync($"/api/v1/branches/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private sealed record ApiErrorEnvelope(ApiError Error);
    private sealed record ApiError(string Code, string Message, object? Details);
}
