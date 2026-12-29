using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using PharmacyAttendance.Application.Common.Interfaces;
using PharmacyAttendance.Application.Features.Branches;
using PharmacyAttendance.Domain.Entities;
using PharmacyAttendance.Domain.Enums;
using PharmacyAttendance.Infrastructure.Persistence;
using Xunit;

namespace PharmacyAttendance.Api.Tests;

/// <summary>
/// RBAC + tenant isolation tests for NFR-SEC-003 and the TC-SEC-01 scenario (SRS §16):
/// "Given owner A of org A and branch B1 of org B, when owner A calls GET /branches/{B1},
/// then the response is 404."
/// </summary>
public sealed class BranchesTenantIsolationTests : IClassFixture<PharmacyAttendanceWebApplicationFactory>
{
    private readonly PharmacyAttendanceWebApplicationFactory _factory;

    public BranchesTenantIsolationTests(PharmacyAttendanceWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private HttpClient CreateAuthenticatedClient(string accessToken)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return client;
    }

    [Fact]
    public async Task TC_SEC_01_OwnerFromOrgA_GetsOrgB_Branch_ReturnsNotFound()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var jwt = scope.ServiceProvider.GetRequiredService<IJwtTokenService>();
        var (_, ownerA) = await TestSeeder.CreateOrganizationWithOwnerAsync(db, "Org A", "+201000000001");
        var (orgB, _) = await TestSeeder.CreateOrganizationWithOwnerAsync(db, "Org B", "+201000000002");
        var branchB1 = await TestSeeder.CreateBranchAsync(db, orgB.Id, "Org B Branch 1");

        var client = CreateAuthenticatedClient(TestSeeder.IssueAccessToken(jwt, ownerA));

        var response = await client.GetAsync($"/api/v1/branches/{branchB1.Id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task OwnerCanGetOwnOrganizationBranch()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var jwt = scope.ServiceProvider.GetRequiredService<IJwtTokenService>();
        var (orgA, ownerA) = await TestSeeder.CreateOrganizationWithOwnerAsync(db, "Org A Own", "+201000000003");
        var branchA1 = await TestSeeder.CreateBranchAsync(db, orgA.Id, "Org A Branch 1");

        var client = CreateAuthenticatedClient(TestSeeder.IssueAccessToken(jwt, ownerA));

        var response = await client.GetAsync($"/api/v1/branches/{branchA1.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var dto = await response.Content.ReadFromJsonAsync<BranchDto>();
        Assert.NotNull(dto);
        Assert.Equal(branchA1.Id, dto!.Id);
    }

    [Fact]
    public async Task ListBranches_IsScopedToCallersOrganization()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var jwt = scope.ServiceProvider.GetRequiredService<IJwtTokenService>();
        var (orgA, ownerA) = await TestSeeder.CreateOrganizationWithOwnerAsync(db, "Org A List", "+201000000004");
        var (orgB, _) = await TestSeeder.CreateOrganizationWithOwnerAsync(db, "Org B List", "+201000000005");
        await TestSeeder.CreateBranchAsync(db, orgA.Id, "Org A Branch");
        await TestSeeder.CreateBranchAsync(db, orgB.Id, "Org B Branch");

        var client = CreateAuthenticatedClient(TestSeeder.IssueAccessToken(jwt, ownerA));

        var response = await client.GetAsync("/api/v1/branches");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var branches = await response.Content.ReadFromJsonAsync<List<BranchDto>>();
        Assert.NotNull(branches);
        Assert.Single(branches!);
        Assert.Equal("Org A Branch", branches![0].Name);
    }

    [Fact]
    public async Task GetBranches_WithoutAuthentication_ReturnsUnauthorized()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/v1/branches");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ListBranches_AsEmployee_ReturnsForbidden()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var jwt = scope.ServiceProvider.GetRequiredService<IJwtTokenService>();
        var (orgA, _) = await TestSeeder.CreateOrganizationWithOwnerAsync(db, "Org A Employee", "+201000000006");
        var employee = await TestSeeder.CreateUserAsync(db, orgA.Id, UserRole.Employee, "+201000000007");

        var client = CreateAuthenticatedClient(TestSeeder.IssueAccessToken(jwt, employee));

        var response = await client.GetAsync("/api/v1/branches");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task CreateBranch_AsManager_ReturnsForbidden_OwnerOnly()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var jwt = scope.ServiceProvider.GetRequiredService<IJwtTokenService>();
        var (orgA, _) = await TestSeeder.CreateOrganizationWithOwnerAsync(db, "Org A Manager", "+201000000008");
        var manager = await TestSeeder.CreateUserAsync(db, orgA.Id, UserRole.Manager, "+201000000009");

        var client = CreateAuthenticatedClient(TestSeeder.IssueAccessToken(jwt, manager));

        var response = await client.PostAsJsonAsync("/api/v1/branches",
            new CreateBranchRequest("New Branch", null, 30.05m, 31.24m, 100));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetBranchById_AsManager_ReturnsForbidden_OwnerOnly()
    {
        // SRS §10.2: "GET/PATCH /branches/{id} | owner | Detail / edit | FR-BRN-002" -
        // unlike the branch list, detail access is owner-only, not manager-scoped.
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var jwt = scope.ServiceProvider.GetRequiredService<IJwtTokenService>();
        var (orgA, _) = await TestSeeder.CreateOrganizationWithOwnerAsync(db, "Org A Manager Detail", "+201000000010");
        var manager = await TestSeeder.CreateUserAsync(db, orgA.Id, UserRole.Manager, "+201000000011");
        var branchA1 = await TestSeeder.CreateBranchAsync(db, orgA.Id, "Org A Manager Detail Branch");

        var client = CreateAuthenticatedClient(TestSeeder.IssueAccessToken(jwt, manager));

        var response = await client.GetAsync($"/api/v1/branches/{branchA1.Id}");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
