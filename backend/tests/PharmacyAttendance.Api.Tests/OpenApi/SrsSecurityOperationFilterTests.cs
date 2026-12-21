using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi;
using PharmacyAttendance.Api.OpenApi;

namespace PharmacyAttendance.Api.Tests.OpenApi;

public sealed class SrsSecurityOperationFilterTests
{
    [Fact]
    public void ApplyTo_AddsBearerSecurityRequirement_ForAuthorizedEndpoint()
    {
        var operation = new OpenApiOperation();

        SrsSecurityOperationFilter.ApplyTo(operation, MethodOf<AuthorizedController>(nameof(AuthorizedController.Get)), CreateDocumentWithBearerScheme());

        var requirement = Assert.Single(operation.Security!);
        var scheme = Assert.Single(requirement.Keys);
        Assert.Equal("Bearer", ((OpenApiSecuritySchemeReference)scheme).Reference.Id);
        Assert.Null(operation.Parameters);
    }

    [Fact]
    public void ApplyTo_AddsDeviceIdHeader_ForAttendanceRolePolicy()
    {
        var operation = new OpenApiOperation();

        SrsSecurityOperationFilter.ApplyTo(operation, MethodOf<AttendanceController>(nameof(AttendanceController.CheckIn)), CreateDocumentWithBearerScheme());

        Assert.Single(operation.Security!);
        var parameter = Assert.Single(operation.Parameters!);
        Assert.Equal("X-Device-Id", parameter.Name);
        Assert.True(parameter.Required);
        Assert.Equal(ParameterLocation.Header, parameter.In);
    }

    [Fact]
    public void ApplyTo_LeavesOperationUntouched_ForAnonymousEndpoint()
    {
        var operation = new OpenApiOperation();

        SrsSecurityOperationFilter.ApplyTo(operation, MethodOf<AnonymousController>(nameof(AnonymousController.Register)), CreateDocumentWithBearerScheme());

        Assert.Null(operation.Security);
        Assert.Null(operation.Parameters);
    }

    private static MethodInfo MethodOf<T>(string name) =>
        typeof(T).GetMethod(name, BindingFlags.Public | BindingFlags.Instance)!;

    private static OpenApiDocument CreateDocumentWithBearerScheme() => new()
    {
        Components = new OpenApiComponents
        {
            SecuritySchemes = new Dictionary<string, IOpenApiSecurityScheme>
            {
                ["Bearer"] = new OpenApiSecurityScheme { Type = SecuritySchemeType.Http, Scheme = "bearer" }
            }
        }
    };

    [Authorize(Policy = "ManagerOrOwner")]
    private sealed class AuthorizedController
    {
        public void Get() { }
    }

    [Authorize(Policy = "AttendanceRole")]
    private sealed class AttendanceController
    {
        public void CheckIn() { }
    }

    private sealed class AnonymousController
    {
        public void Register() { }
    }
}
