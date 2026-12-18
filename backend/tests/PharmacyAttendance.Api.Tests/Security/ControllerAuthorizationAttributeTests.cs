using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using PharmacyAttendance.Api.Controllers;

namespace PharmacyAttendance.Api.Tests.Security;

/// <summary>
/// NFR-SEC-003: "RBAC + tenant isolation enforced on every endpoint". These tests guard
/// against a future change silently removing the [Authorize] policy from a controller or
/// action, since that would bypass RBAC without failing a build.
/// </summary>
public sealed class ControllerAuthorizationAttributeTests
{
    [Theory]
    [InlineData(typeof(BranchesController), null, "Create", "OwnerOnly")]
    [InlineData(typeof(BranchesController), null, "List", "ManagerOrOwner")]
    [InlineData(typeof(BranchesController), null, "GetById", "ManagerOrOwner")]
    [InlineData(typeof(EmployeesController), "ManagerOrOwner", null, null)]
    public void Endpoint_RequiresExpectedPolicy(Type controllerType, string? classPolicy, string? methodName, string? methodPolicy)
    {
        if (classPolicy is not null)
        {
            var classAttribute = controllerType.GetCustomAttribute<AuthorizeAttribute>();
            Assert.NotNull(classAttribute);
            Assert.Equal(classPolicy, classAttribute!.Policy);
            return;
        }

        var method = controllerType.GetMethod(methodName!, BindingFlags.Public | BindingFlags.Instance);
        Assert.NotNull(method);

        var attribute = method!.GetCustomAttribute<AuthorizeAttribute>()
            ?? controllerType.GetCustomAttribute<AuthorizeAttribute>();
        Assert.NotNull(attribute);
        Assert.Equal(methodPolicy, attribute!.Policy);
    }

    [Fact]
    public void EmployeesController_ResetDevice_InheritsClassLevelPolicy()
    {
        var method = typeof(EmployeesController).GetMethod(nameof(EmployeesController.ResetDevice), BindingFlags.Public | BindingFlags.Instance);
        Assert.NotNull(method);
        Assert.Null(method!.GetCustomAttribute<AuthorizeAttribute>());

        var classAttribute = typeof(EmployeesController).GetCustomAttribute<AuthorizeAttribute>();
        Assert.NotNull(classAttribute);
        Assert.Equal("ManagerOrOwner", classAttribute!.Policy);
    }
}
