using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using PharmacyAttendance.Api.OpenApi;

namespace PharmacyAttendance.Api.Tests.OpenApi;

public sealed class EndpointAuthorizationInspectorTests
{
    [Fact]
    public void RequiresAuthorization_False_ForNullMethod() =>
        Assert.False(EndpointAuthorizationInspector.RequiresAuthorization(null));

    [Fact]
    public void RequiresAuthorization_False_WithoutAuthorizeAttribute() =>
        Assert.False(EndpointAuthorizationInspector.RequiresAuthorization(MethodOf<AnonymousController>(nameof(AnonymousController.Get))));

    [Fact]
    public void RequiresAuthorization_True_WhenMethodHasAuthorize() =>
        Assert.True(EndpointAuthorizationInspector.RequiresAuthorization(MethodOf<AnonymousController>(nameof(AnonymousController.ProtectedAction))));

    [Fact]
    public void RequiresAuthorization_True_WhenControllerHasAuthorize() =>
        Assert.True(EndpointAuthorizationInspector.RequiresAuthorization(MethodOf<AuthorizedController>(nameof(AuthorizedController.Get))));

    [Fact]
    public void RequiresAuthorization_False_WhenActionIsAllowAnonymous_EvenUnderAuthorizedController() =>
        Assert.False(EndpointAuthorizationInspector.RequiresAuthorization(MethodOf<AuthorizedController>(nameof(AuthorizedController.AnonymousAction))));

    [Fact]
    public void RequiresDeviceId_False_ForNullMethod() =>
        Assert.False(EndpointAuthorizationInspector.RequiresDeviceId(null));

    [Fact]
    public void RequiresDeviceId_False_WithoutAttendanceRolePolicy() =>
        Assert.False(EndpointAuthorizationInspector.RequiresDeviceId(MethodOf<AuthorizedController>(nameof(AuthorizedController.Get))));

    [Fact]
    public void RequiresDeviceId_True_WhenPolicyIsAttendanceRole() =>
        Assert.True(EndpointAuthorizationInspector.RequiresDeviceId(MethodOf<AttendanceController>(nameof(AttendanceController.CheckIn))));

    [Fact]
    public void RequiresDeviceId_True_WhenPolicyIsOnMethodNotController() =>
        Assert.True(EndpointAuthorizationInspector.RequiresDeviceId(MethodOf<AnonymousController>(nameof(AnonymousController.AttendancePolicyAction))));

    private static MethodInfo MethodOf<T>(string name) =>
        typeof(T).GetMethod(name, BindingFlags.Public | BindingFlags.Instance)!;

    private sealed class AnonymousController
    {
        public void Get() { }

        [Authorize]
        public void ProtectedAction() { }

        [Authorize(Policy = "AttendanceRole")]
        public void AttendancePolicyAction() { }
    }

    [Authorize(Policy = "ManagerOrOwner")]
    private sealed class AuthorizedController
    {
        public void Get() { }

        [AllowAnonymous]
        public void AnonymousAction() { }
    }

    [Authorize(Policy = "AttendanceRole")]
    private sealed class AttendanceController
    {
        public void CheckIn() { }
    }
}
