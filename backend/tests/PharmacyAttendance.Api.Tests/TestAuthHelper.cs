using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using PharmacyAttendance.Application.Features.Auth;
using PharmacyAttendance.Application.Features.Branches;
using PharmacyAttendance.Application.Features.Employees;

namespace PharmacyAttendance.Api.Tests;

internal static class TestAuthHelper
{
    // Matches the camelCase, case-insensitive System.Text.Json web defaults the
    // API's controllers serialize responses with (AddControllers()).
    public static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static async Task<AuthResponse> RegisterOwnerAsync(
        HttpClient client, string organizationName, string mobile, string password = "Passw0rd1", string fullName = "Owner User")
    {
        var response = await client.PostAsJsonAsync("/api/v1/auth/owner/register",
            new RegisterOwnerRequest(fullName, mobile, password, organizationName, null), JsonOptions);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions))!;
    }

    public static async Task<BranchDto> CreateBranchAsync(
        HttpClient client, string ownerAccessToken, string name = "Main Branch", decimal lat = 30.04m, decimal lng = 31.23m, int radiusM = 100)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/branches")
        {
            Content = JsonContent.Create(new CreateBranchRequest(name, null, lat, lng, radiusM), options: JsonOptions)
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", ownerAccessToken);

        var response = await client.SendAsync(request);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<BranchDto>(JsonOptions))!;
    }

    public static async Task<InviteCodeResponse> CreateEmployeeAsync(
        HttpClient client, string managerOrOwnerAccessToken, string mobile, string role, Guid[] branchIds, string fullName = "Employee User")
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/employees")
        {
            Content = JsonContent.Create(new CreateEmployeeRequest(fullName, mobile, null, role, branchIds, null), options: JsonOptions)
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", managerOrOwnerAccessToken);

        var response = await client.SendAsync(request);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<InviteCodeResponse>(JsonOptions))!;
    }

    public static async Task<AuthResponse> ActivateAsync(
        HttpClient client, string mobile, string inviteCode, string password = "Passw0rd1", string deviceFingerprint = "device-1", string platform = "android")
    {
        var response = await client.PostAsJsonAsync("/api/v1/auth/activate",
            new ActivateInviteRequest(mobile, inviteCode, password, deviceFingerprint, platform), JsonOptions);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions))!;
    }

    public static HttpRequestMessage Authorized(this HttpRequestMessage request, string accessToken)
    {
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return request;
    }

    private static int _mobileSeq = 100_000;

    public static string NextMobile() => $"+201{Interlocked.Increment(ref _mobileSeq)}";
}
