using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using PharmacyAttendance.Api.Authorization;

namespace PharmacyAttendance.Api.Tests.Authorization;

/// <summary>
/// NFR-SEC-003 + the error shape in AGENTS.md / SRS §10.1 require a DeviceBoundRequirement
/// failure to come back as <c>{error:{code:"DEVICE_NOT_BOUND",...}}</c> with HTTP 403, not a
/// bare empty 403, while leaving every other authorization outcome to the framework default.
/// </summary>
public sealed class SrsAuthorizationMiddlewareResultHandlerTests
{
    [Fact]
    public async Task DeviceBoundFailure_WritesDeviceNotBoundBody()
    {
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();
        var policy = new AuthorizationPolicyBuilder().RequireAssertion(_ => true).Build();
        var failure = AuthorizationFailure.Failed([new DeviceBoundRequirement()]);
        var result = PolicyAuthorizationResult.Forbid(failure);
        var sut = new SrsAuthorizationMiddlewareResultHandler();
        var nextCalled = false;

        await sut.HandleAsync(_ => { nextCalled = true; return Task.CompletedTask; }, context, policy, result);

        Assert.False(nextCalled);
        Assert.Equal(StatusCodes.Status403Forbidden, context.Response.StatusCode);
        context.Response.Body.Seek(0, SeekOrigin.Begin);
        var body = Encoding.UTF8.GetString(((MemoryStream)context.Response.Body).ToArray());
        using var json = JsonDocument.Parse(body);
        Assert.Equal("DEVICE_NOT_BOUND", json.RootElement.GetProperty("error").GetProperty("code").GetString());
    }

    [Fact]
    public async Task RoleFailure_FallsBackToDefaultHandler_NoDeviceNotBoundBody()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        var provider = services.BuildServiceProvider();

        var context = new DefaultHttpContext { RequestServices = provider };
        context.Response.Body = new MemoryStream();
        var policy = new AuthorizationPolicyBuilder().RequireRole("Owner").Build();
        var failure = AuthorizationFailure.Failed(policy.Requirements);
        var result = PolicyAuthorizationResult.Forbid(failure);
        var sut = new SrsAuthorizationMiddlewareResultHandler();

        await sut.HandleAsync(_ => Task.CompletedTask, context, policy, result);

        Assert.Equal(StatusCodes.Status403Forbidden, context.Response.StatusCode);
        context.Response.Body.Seek(0, SeekOrigin.Begin);
        var body = Encoding.UTF8.GetString(((MemoryStream)context.Response.Body).ToArray());
        Assert.DoesNotContain("DEVICE_NOT_BOUND", body);
    }
}
