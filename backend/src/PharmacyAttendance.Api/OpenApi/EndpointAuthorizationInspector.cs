using System.Reflection;
using Microsoft.AspNetCore.Authorization;

namespace PharmacyAttendance.Api.OpenApi;

// Reads the same [Authorize]/[AllowAnonymous] metadata ASP.NET Core's auth
// middleware uses, so the generated OpenAPI doc (NFR-MNT-003) reflects the
// SRS §10.1 auth conventions without duplicating policy names elsewhere.
public static class EndpointAuthorizationInspector
{
    public static bool RequiresAuthorization(MethodInfo? methodInfo)
    {
        if (methodInfo is null) return false;
        if (HasAttribute<AllowAnonymousAttribute>(methodInfo)) return false;
        return HasAttribute<AuthorizeAttribute>(methodInfo);
    }

    // SRS §10.1: "Authorization: Bearer <access_token>, plus header X-Device-Id for attendance roles."
    public static bool RequiresDeviceId(MethodInfo? methodInfo) =>
        GetAuthorizeAttributes(methodInfo).Any(a => a.Policy == "AttendanceRole");

    private static bool HasAttribute<T>(MethodInfo methodInfo) where T : Attribute =>
        methodInfo.GetCustomAttributes<T>(inherit: true).Any() ||
        (methodInfo.DeclaringType?.GetCustomAttributes<T>(inherit: true).Any() ?? false);

    private static IEnumerable<AuthorizeAttribute> GetAuthorizeAttributes(MethodInfo? methodInfo)
    {
        if (methodInfo is null) yield break;

        foreach (var attribute in methodInfo.GetCustomAttributes<AuthorizeAttribute>(inherit: true))
            yield return attribute;

        if (methodInfo.DeclaringType is null) yield break;

        foreach (var attribute in methodInfo.DeclaringType.GetCustomAttributes<AuthorizeAttribute>(inherit: true))
            yield return attribute;
    }
}
