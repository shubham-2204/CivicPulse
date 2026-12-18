using System.Reflection;
using CivicPulse.Api.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;

namespace CivicPulse.UnitTests.Api;

/// <summary>
/// Endpoint inventory / authorisation matrix seed (IMP-078, TRD §27.4).
/// Extended as each API is mapped.
/// </summary>
public sealed class EndpointInventoryTests
{
    private static readonly (string Method, string Template, string Auth)[] _expected =
    [
        ("GET", "api/v1/health", "Anonymous"),
        ("GET", "api/v1/session", "Anonymous"),
        ("GET", "api/v1/catalogue", "Anonymous"),
        ("GET", "api/v1/zones", "Anonymous"),
        ("GET", "api/v1/public/statistics", "Anonymous"),
        ("GET", "api/v1/public/tracking/{reference}", "Anonymous"),
        ("GET", "api/v1/exports/complaints.csv", "AnyUser"),
        ("GET", "api/v1/locations/localities", "AnyUser"),
        ("GET", "api/v1/locations/search", "AnyUser"),
        ("GET", "api/v1/locations/reverse", "AnyUser"),
        ("GET", "api/v1/complaints/similar", "Citizen"),
        ("POST", "api/v1/complaints", "Citizen"),
        ("GET", "api/v1/complaints/{id:long}", "AnyUser"),
        ("PUT", "api/v1/complaints/{id:long}", "Citizen"),
        ("GET", "api/v1/complaints/{id:long}/evidence/{evidenceId:long}", "AnyUser"),
        ("POST", "api/v1/complaints/{id:long}/confirm", "Citizen"),
        ("POST", "api/v1/complaints/{id:long}/reopen", "Citizen"),
        ("POST", "api/v1/complaints/{id:long}/delete", "Citizen"),
        ("POST", "api/v1/complaints/{id:long}/restore", "Citizen"),
        ("POST", "api/v1/complaints/{id:long}/assign", "Administrator"),
        ("POST", "api/v1/complaints/{id:long}/reject", "Administrator"),
        ("POST", "api/v1/complaints/{id:long}/start", "Officer"),
        ("POST", "api/v1/complaints/{id:long}/progress", "Officer"),
        ("POST", "api/v1/complaints/{id:long}/resolve", "Officer"),
        ("GET", "api/v1/officer/complaints", "Officer"),
        ("GET", "api/v1/officer/dashboard", "Officer"),
        ("GET", "api/v1/admin/complaints", "Administrator"),
        ("GET", "api/v1/admin/dashboard", "Administrator"),
        ("GET", "api/v1/admin/officers", "Administrator"),
        ("POST", "api/v1/admin/officers", "Administrator"),
        ("POST", "api/v1/admin/officers/{id:long}/enable", "Administrator"),
        ("POST", "api/v1/admin/officers/{id:long}/disable", "Administrator"),
        ("GET", "api/v1/me/complaints", "Citizen"),
        ("GET", "api/v1/me/complaints/deleted", "Citizen"),
        ("GET", "api/v1/community/map", "AnyUser"),
        ("GET", "api/v1/community/feed", "AnyUser"),
        ("GET", "api/v1/community/issues/{id:long}", "AnyUser"),
        ("POST", "api/v1/community/issues/{id:long}/support", "Citizen"),
        ("GET", "api/v1/insights", "AnyUser"),
        ("GET", "api/v1/profile", "AnyUser"),
        ("PUT", "api/v1/profile", "AnyUser"),
        ("POST", "api/v1/auth/register", "Anonymous"),
        ("POST", "api/v1/auth/login", "Anonymous"),
        ("POST", "api/v1/auth/logout", "Anonymous"),
        ("PUT", "api/v1/preferences", "Anonymous"),
    ];

    [Fact]
    [Trait("Req", "IMP-078")]
    [Trait("Req", "TD-36")]
    public void MappedEndpoints_MatchInventory_AndAnonymousSurface()
    {
        var mapped = DiscoverEndpoints().OrderBy(e => e.Template).ThenBy(e => e.Method).ToArray();
        var expected = _expected.OrderBy(e => e.Template).ThenBy(e => e.Method).ToArray();

        Assert.Equal(expected.Length, mapped.Length);
        for (var i = 0; i < expected.Length; i++)
        {
            Assert.Equal(expected[i].Method, mapped[i].Method);
            Assert.Equal(expected[i].Template, mapped[i].Template);
            Assert.Equal(expected[i].Auth, mapped[i].Auth);
        }
    }

    [Fact]
    [Trait("Req", "IMP-139")]
    public void Inventory_HasNoAdministrationEventsReadPath()
    {
        foreach (var endpoint in DiscoverEndpoints())
        {
            Assert.DoesNotContain(
                "administration",
                endpoint.Template,
                StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(
                "admin-event",
                endpoint.Template,
                StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    [Trait("Req", "IMP-078")]
    public void EveryMappedEndpoint_HasExplicitAuthAttribute()
    {
        foreach (var endpoint in DiscoverEndpoints())
        {
            Assert.False(
                string.Equals(endpoint.Auth, "Missing", StringComparison.Ordinal),
                $"{endpoint.Method} {endpoint.Template} has no AllowAnonymous/Authorize attribute.");
        }
    }

    private static List<(string Method, string Template, string Auth)> DiscoverEndpoints()
    {
        var assembly = typeof(CivicPulse.Api.Controllers.HealthController).Assembly;
        var list = new List<(string Method, string Template, string Auth)>();

        foreach (var type in assembly.GetTypes().Where(t => t.IsClass && !t.IsAbstract))
        {
            if (type.GetCustomAttribute<ApiControllerAttribute>() is null)
            {
                continue;
            }

            var controllerRoute = type.GetCustomAttribute<RouteAttribute>()?.Template ?? string.Empty;
            foreach (var method in type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly))
            {
                foreach (var http in method.GetCustomAttributes().OfType<HttpMethodAttribute>())
                {
                    var actionRoute = http.Template ?? string.Empty;
                    var template = Combine(controllerRoute, actionRoute);
                    var auth = DescribeAuth(type, method);
                    var verb = http.HttpMethods.First();
                    list.Add((verb, template, auth));
                }
            }
        }

        return list;
    }

    private static string DescribeAuth(Type controller, MethodInfo method)
    {
        if (method.GetCustomAttribute<AllowAnonymousAttribute>() is not null
            || controller.GetCustomAttribute<AllowAnonymousAttribute>() is not null)
        {
            return "Anonymous";
        }

        var authorize = method.GetCustomAttribute<AuthorizeAttribute>()
            ?? controller.GetCustomAttribute<AuthorizeAttribute>();
        if (authorize is null)
        {
            return "Missing";
        }

        if (!string.IsNullOrEmpty(authorize.Policy))
        {
            return authorize.Policy;
        }

        return AuthPolicies.AnyUser;
    }

    private static string Combine(string controller, string action)
    {
        var left = controller.Trim('/');
        var right = action.Trim('/');
        if (string.IsNullOrEmpty(right))
        {
            return left;
        }

        if (string.IsNullOrEmpty(left))
        {
            return right;
        }

        return left + "/" + right;
    }
}
