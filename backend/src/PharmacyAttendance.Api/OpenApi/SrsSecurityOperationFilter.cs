using System.Reflection;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace PharmacyAttendance.Api.OpenApi;

// Documents the SRS §10.1 API conventions on every generated OpenAPI operation:
// the bearer token for [Authorize]'d endpoints, and the X-Device-Id header that
// attendance-role (Employee/Manager) callers must send.
public sealed class SrsSecurityOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context) =>
        ApplyTo(operation, context.MethodInfo, context.Document);

    public static void ApplyTo(OpenApiOperation operation, MethodInfo? methodInfo, OpenApiDocument document)
    {
        if (EndpointAuthorizationInspector.RequiresAuthorization(methodInfo))
        {
            operation.Security ??= [];
            operation.Security.Add(new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference("Bearer", document)] = []
            });
        }

        if (EndpointAuthorizationInspector.RequiresDeviceId(methodInfo))
        {
            operation.Parameters ??= [];
            operation.Parameters.Add(new OpenApiParameter
            {
                Name = "X-Device-Id",
                In = ParameterLocation.Header,
                Required = true,
                Description = "Required for attendance-role (Employee/Manager) callers (docs/SRS.md §10.1).",
                Schema = new OpenApiSchema { Type = JsonSchemaType.String, Format = "uuid" }
            });
        }
    }
}
