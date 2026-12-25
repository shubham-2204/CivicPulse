using System.Net;
using System.Text.RegularExpressions;
using CivicPulse.Api.Security;
using CivicPulse.IntegrationTests.Officer;
using CivicPulse.IntegrationTests.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace CivicPulse.IntegrationTests.Api;

/// <summary>
/// Endpoint inventory. The running application's real endpoint table is compared with the
/// 45 product endpoints, so an endpoint that is added, renamed, removed or left without
/// authorisation fails here, and no endpoint exists for an excluded product area.
/// </summary>
[Collection("civicpulse-db")]
public sealed partial class EndpointInventoryApiTests
{
    private enum Access
    {
        Anonymous,
        SignedIn,
        AuthenticatedOnly,
        Citizen,
        Officer,
        Administrator,
    }

    /// <summary>The product endpoint overview: name, method, route and access.</summary>
    private static readonly Expected[] _inventory =
    [
        new("health", "GET", "/api/v1/health", Access.Anonymous),
        new("session", "GET", "/api/v1/session", Access.Anonymous),
        new("register", "POST", "/api/v1/auth/register", Access.Anonymous),
        new("login", "POST", "/api/v1/auth/login", Access.Anonymous),
        new("logout", "POST", "/api/v1/auth/logout", Access.Anonymous),
        new("preferences", "PUT", "/api/v1/preferences", Access.Anonymous),
        new("catalogue", "GET", "/api/v1/catalogue", Access.Anonymous),
        new("zones", "GET", "/api/v1/zones", Access.Anonymous),
        new("public-statistics", "GET", "/api/v1/public/statistics", Access.Anonymous),
        new("public-tracking", "GET", "/api/v1/public/tracking/{reference}", Access.Anonymous),
        new("get-profile", "GET", "/api/v1/profile", Access.SignedIn),
        new("update-profile", "PUT", "/api/v1/profile", Access.SignedIn),
        new("localities", "GET", "/api/v1/locations/localities", Access.SignedIn),
        new("address-search", "GET", "/api/v1/locations/search", Access.SignedIn),
        new("reverse-geocode", "GET", "/api/v1/locations/reverse", Access.SignedIn),
        new("similar", "GET", "/api/v1/complaints/similar", Access.Citizen),
        new("submit", "POST", "/api/v1/complaints", Access.Citizen),
        new("edit-refusal", "PUT", "/api/v1/complaints/{id}", Access.Citizen),
        new("my-complaints", "GET", "/api/v1/me/complaints", Access.Citizen),
        new("my-deleted", "GET", "/api/v1/me/complaints/deleted", Access.Citizen),
        new("officer-list", "GET", "/api/v1/officer/complaints", Access.Officer),
        new("admin-list", "GET", "/api/v1/admin/complaints", Access.Administrator),
        new("detail", "GET", "/api/v1/complaints/{id}", Access.SignedIn),
        new("evidence", "GET", "/api/v1/complaints/{id}/evidence/{evidenceId}", Access.SignedIn),
        new("assign", "POST", "/api/v1/complaints/{id}/assign", Access.Administrator),
        new("reject", "POST", "/api/v1/complaints/{id}/reject", Access.Administrator),
        new("start", "POST", "/api/v1/complaints/{id}/start", Access.Officer),
        new("progress", "POST", "/api/v1/complaints/{id}/progress", Access.Officer),
        new("resolve", "POST", "/api/v1/complaints/{id}/resolve", Access.Officer),
        new("confirm", "POST", "/api/v1/complaints/{id}/confirm", Access.Citizen),
        new("reopen", "POST", "/api/v1/complaints/{id}/reopen", Access.Citizen),
        new("delete", "POST", "/api/v1/complaints/{id}/delete", Access.Citizen),
        new("restore", "POST", "/api/v1/complaints/{id}/restore", Access.Citizen),
        new("community-map", "GET", "/api/v1/community/map", Access.SignedIn),
        new("community-feed", "GET", "/api/v1/community/feed", Access.SignedIn),
        new("community-issue", "GET", "/api/v1/community/issues/{id}", Access.SignedIn),
        new("community-support", "POST", "/api/v1/community/issues/{id}/support", Access.Citizen),
        new("insights", "GET", "/api/v1/insights", Access.SignedIn),
        new("admin-dashboard", "GET", "/api/v1/admin/dashboard", Access.Administrator),
        new("officer-dashboard", "GET", "/api/v1/officer/dashboard", Access.Officer),
        new("csv-export", "GET", "/api/v1/exports/complaints.csv", Access.SignedIn),
        new("list-officers", "GET", "/api/v1/admin/officers", Access.Administrator),
        new("create-officer", "POST", "/api/v1/admin/officers", Access.Administrator),
        new("enable-officer", "POST", "/api/v1/admin/officers/{id}/enable", Access.Administrator),
        new("disable-officer", "POST", "/api/v1/admin/officers/{id}/disable", Access.Administrator),
    ];

    /// <summary>
    /// Endpoints that exist only when the host runs in the Testing environment (Program.cs maps them
    /// only there); each must still require authorisation. Anything else beyond the inventory fails.
    /// </summary>
    private static readonly string[] _testingOnly = ["GET /api/v1/__session-probe"];

    /// <summary>The SPA entry routes; they are not API endpoints and serve GET and HEAD anonymously.</summary>
    private static readonly string[] _spaEntryRoutes = ["/", "/{**path}"];

    /// <summary>
    /// Product areas that have no endpoint. A mapped route whose words contain any
    /// fragment fails; whole-word fragments match a complete route word.
    /// </summary>
    private static readonly Excluded[] _excluded =
    [
        new("notifications", "notifications, e-mail, SMS, push", ["notif", "mail", "sms", "whatsapp", "push", "inbox", "subscri"], []),
        new("escalation", "escalation, schedules, reminders, background jobs", ["escalat", "schedul", "remind", "timer"], ["job", "jobs"]),
        new("catalogue-admin", "department, category and SLA administration", ["department", "categor", "target", "sla"], []),
        new("officer-edit", "officer edit, officer reset", ["reset", "password", "passwd"], []),
        new("password-recovery", "password change, verification, MFA, lock-out, throttling", ["verif", "otp", "mfa", "lockout", "unlock", "throttl", "ratelimit", "rate-limit"], []),
        new("appeal", "appeal, automatic closing", ["appeal", "autoclose", "auto-close"], []),
        new("audit-viewer", "administrative audit viewer", ["audit", "administration", "admin-event"], ["events", "event"]),
        new("chat", "chat and comments", ["chat", "comment", "message"], []),
        new("reports", "reports, trends, performance, balancing", ["trend", "perform", "complian", "balanc"], ["reports", "report"]),
        new("multi-city", "multi-city", ["tenant", "cities"], ["city"]),
        new("merge", "merging linked complaints", ["merge", "linked"], []),
        new("support-withdraw", "withdraw support, change anonymity, hard delete", ["withdraw", "unsupport", "anonymity", "hard", "purge", "permanent", "destroy"], []),
        new("ai", "AI functions", ["predict", "classif", "chatbot", "autotag", "summar"], ["ai", "llm", "gpt"]),
        new("account-erasure", "account deletion, erasure, personal-data export", ["account", "erase", "erasure", "gdpr", "personal"], []),
        new("hosting", "container or cloud hosting", ["docker", "kubernetes", "render", "deploy"], []),
        new("key-rotation", "key rotation", ["rotat"], []),
    ];

    /// <summary>Requests (as a signed-in citizen) to items that must not exist: 404 or 405, never 2xx, 401 or 403.</summary>
    private static readonly Probe[] _probes =
    [
        new("POST", "/api/v1/notifications", "notifications"),
        new("POST", "/api/v1/auth/forgot-password", "password-recovery"),
        new("POST", "/api/v1/auth/reset-password", "password-recovery"),
        new("POST", "/api/v1/profile/password", "password-recovery"),
        new("POST", "/api/v1/auth/verify-email", "password-recovery"),
        new("POST", "/api/v1/complaints/1/escalate", "escalation"),
        new("POST", "/api/v1/admin/departments", "catalogue-admin"),
        new("PUT", "/api/v1/admin/categories/1", "catalogue-admin"),
        new("DELETE", "/api/v1/admin/departments/1", "catalogue-admin"),
        new("PUT", "/api/v1/admin/officers/1", "officer-edit"),
        new("PATCH", "/api/v1/admin/officers/1", "officer-edit"),
        new("DELETE", "/api/v1/admin/officers/1", "officer-edit"),
        new("GET", "/api/v1/admin/audit", "audit-viewer"),
        new("GET", "/api/v1/admin/events", "audit-viewer"),
        new("POST", "/api/v1/complaints/1/hard-delete", "hard-delete"),
        new("POST", "/api/v1/complaints/1/appeal", "appeal"),
        new("POST", "/api/v1/complaints/1/comments", "chat"),
        new("POST", "/api/v1/complaints/1/merge", "merge"),
        new("POST", "/api/v1/complaints/1/anonymity", "support-withdraw"),
        new("DELETE", "/api/v1/community/issues/1/support", "support-withdraw"),
        new("DELETE", "/api/v1/profile", "account-erasure"),
        new("GET", "/api/v1/me/export", "account-erasure"),
        new("GET", "/api/v1/exports/personal-data.csv", "account-erasure"),
    ];

    private readonly DatabaseFixture _fixture;

    public EndpointInventoryApiTests(DatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public void Inventory_table_is_the_45_endpoints_of_the_endpoint_overview()
    {
        Assert.Equal(45, _inventory.Length);
        Assert.Equal(45, _inventory.Select(e => e.Id).Distinct().Count());
        Assert.Equal(45, _inventory.Select(e => $"{e.Method} {e.Route}").Distinct().Count());
    }

    [Fact]
    public async Task Mapped_api_endpoints_are_exactly_the_45_of_the_endpoint_overview()
    {
        var mapped = await LoadMappedAsync();
        var api = mapped.Where(IsApi).Where(e => !IsTestingOnly(e)).ToList();

        var expectedKeys = _inventory.Select(e => $"{e.Method} {e.Route}").ToHashSet(StringComparer.Ordinal);
        var mappedKeys = api.Select(e => e.Key).ToList();

        var duplicates = mappedKeys.GroupBy(k => k).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
        var unexpected = mappedKeys.Where(k => !expectedKeys.Contains(k)).Distinct().Order().ToList();
        var missing = _inventory
            .Where(e => !mappedKeys.Contains($"{e.Method} {e.Route}"))
            .Select(e => $"{e.Id} {e.Method} {e.Route}")
            .ToList();

        Assert.True(
            duplicates.Count == 0 && unexpected.Count == 0 && missing.Count == 0,
            "The mapped /api endpoints differ from the product inventory."
            + $"{Environment.NewLine}Not in the inventory: {Join(unexpected)}"
            + $"{Environment.NewLine}Missing from the application: {Join(missing)}"
            + $"{Environment.NewLine}Mapped twice: {Join(duplicates)}");

        Assert.Equal(45, api.Count);
    }

    [Fact]
    public async Task Only_the_declared_testing_probe_and_the_spa_entry_pages_exist_beyond_the_inventory()
    {
        var mapped = await LoadMappedAsync();

        var testing = mapped.Where(IsApi).Where(IsTestingOnly).ToList();
        foreach (var probe in testing)
        {
            Assert.True(
                probe.Access is Access.SignedIn or Access.AuthenticatedOnly,
                $"{probe.Key} is a test-only endpoint and must still require authorisation.");
        }

        var outside = mapped.Where(e => !IsApi(e)).ToList();
        foreach (var endpoint in outside)
        {
            Assert.Contains(endpoint.Route, _spaEntryRoutes);
            Assert.Equal(["GET", "HEAD"], endpoint.Methods.Order().ToArray());
            Assert.Equal(Access.Anonymous, endpoint.Access);
        }
    }

    [Fact]
    public async Task Every_mapped_endpoint_declares_authorisation_and_matches_its_access_of_the_endpoint_overview()
    {
        var mapped = await LoadMappedAsync();

        var problems = new List<string>();
        foreach (var endpoint in mapped)
        {
            if (endpoint.AuthProblem is not null)
            {
                problems.Add($"{endpoint.Key}: {endpoint.AuthProblem}");
            }
        }

        foreach (var expected in _inventory)
        {
            var endpoint = mapped.FirstOrDefault(e => e.Key == $"{expected.Method} {expected.Route}");
            if (endpoint is not null && endpoint.AuthProblem is null && endpoint.Access != expected.Access)
            {
                problems.Add(
                    $"{expected.Id} {endpoint.Key}: access is {endpoint.Access}, inventory says {expected.Access}.");
            }
        }

        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }

    [Fact]
    public async Task The_inventory_has_17_post_3_put_25_get_and_no_patch_or_delete()
    {
        var mapped = (await LoadMappedAsync()).Where(IsApi).Where(e => !IsTestingOnly(e)).ToList();

        var methods = mapped.SelectMany(e => e.Methods).GroupBy(m => m).ToDictionary(g => g.Key, g => g.Count());

        Assert.Equal(25, methods.GetValueOrDefault("GET"));
        Assert.Equal(17, methods.GetValueOrDefault("POST"));
        Assert.Equal(3, methods.GetValueOrDefault("PUT"));
        Assert.Equal(3, methods.Count);
        Assert.All(mapped, e => Assert.Single(e.Methods));
    }

    [Fact]
    public async Task No_mapped_route_serves_an_excluded_item()
    {
        var mapped = (await LoadMappedAsync()).Where(IsApi).ToList();

        var hits = new List<string>();
        foreach (var endpoint in mapped)
        {
            var words = WordsOf(endpoint.Route);
            foreach (var item in _excluded)
            {
                var hit = item.Contains.FirstOrDefault(f => words.Any(w => w.Contains(f, StringComparison.Ordinal)))
                    ?? item.WholeWords.FirstOrDefault(f => words.Contains(f));
                if (hit is not null)
                {
                    hits.Add($"{endpoint.Key} matches '{hit}' ({item.Ids}: {item.Description}).");
                }
            }
        }

        Assert.True(hits.Count == 0, string.Join(Environment.NewLine, hits));

        // The only export is the caller's own complaint CSV; the only officer writes are create, enable, disable.
        Assert.Equal(
            ["GET /api/v1/exports/complaints.csv"],
            mapped.Where(e => e.Route.Contains("export", StringComparison.Ordinal)).Select(e => e.Key));
        Assert.Equal(
            [
                "GET /api/v1/admin/officers",
                "POST /api/v1/admin/officers",
                "POST /api/v1/admin/officers/{id}/disable",
                "POST /api/v1/admin/officers/{id}/enable",
            ],
            mapped.Where(e => e.Route.StartsWith("/api/v1/admin/officers", StringComparison.Ordinal))
                .Select(e => e.Key)
                .Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task Excluded_items_are_not_reachable_over_http()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();

        // Unmapped /api paths answer PAGE_NOT_FOUND for anonymous callers as well, so absence is
        // also proved as a signed-in citizen, whose request reaches routing.
        using var visitor = factory.CreateClient(new() { HandleCookies = true });
        using (var denied = await visitor.PostAsync(
                   "/api/v1/notifications", content: null, TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.NotFound, denied.StatusCode);
        }

        using var client = factory.CreateClient(new() { HandleCookies = true });
        await OfficerTestSupport.RegisterAndSignInCitizenAsync(client, "inventory-citizen@example.com");

        var failures = new List<string>();
        foreach (var probe in _probes)
        {
            using var request = new HttpRequestMessage(new HttpMethod(probe.Method), probe.Path);
            using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
            if (response.StatusCode is not (HttpStatusCode.NotFound or HttpStatusCode.MethodNotAllowed))
            {
                failures.Add(
                    $"{probe.Method} {probe.Path} ({probe.Ids}) answered {(int)response.StatusCode}, expected 404 or 405.");
            }
        }

        Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
    }

    private static bool IsApi(Mapped endpoint) =>
        endpoint.Route.StartsWith("/api/", StringComparison.OrdinalIgnoreCase);

    private static bool IsTestingOnly(Mapped endpoint) => _testingOnly.Contains(endpoint.Key);

    private static string Join(IEnumerable<string> values)
    {
        var list = values.ToList();
        return list.Count == 0 ? "(none)" : string.Join("; ", list);
    }

    private static string[] WordsOf(string route) =>
        route.ToLowerInvariant()
            .Split(['/', '{', '}', '.', '_', ':'], StringSplitOptions.RemoveEmptyEntries);

    private async Task<List<Mapped>> LoadMappedAsync()
    {
        await using var factory = _fixture.CreateApiFactory();
        var source = factory.Services.GetRequiredService<EndpointDataSource>();

        var list = new List<Mapped>();
        foreach (var endpoint in source.Endpoints)
        {
            var route = endpoint as RouteEndpoint
                ?? throw new InvalidOperationException(
                    $"Endpoint '{endpoint.DisplayName}' is not a route endpoint; the inventory cannot classify it.");

            var methods = endpoint.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods
                .Select(m => m.ToUpperInvariant())
                .ToArray() ?? [];

            list.Add(Classify(route, methods));
        }

        return list;
    }

    private static Mapped Classify(RouteEndpoint endpoint, string[] methods)
    {
        var text = "/" + (endpoint.RoutePattern.RawText ?? string.Empty).TrimStart('/');
        var normalised = ConstraintRegex().Replace(text, "{$1}");

        var (access, problem) = methods.Length == 0
            ? (Access.Anonymous, "has no HTTP method constraint.")
            : ClassifyAuthorisation(endpoint);

        return new Mapped(normalised, methods, access, problem);
    }

    private static (Access Access, string? Problem) ClassifyAuthorisation(RouteEndpoint endpoint)
    {
        var anonymous = endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null;
        var authorize = endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>().ToList();

        if (anonymous)
        {
            return authorize.Count > 0
                ? (Access.Anonymous, "has both AllowAnonymous and Authorize; the intent is ambiguous.")
                : (Access.Anonymous, null);
        }

        if (authorize.Count == 0)
        {
            return (
                Access.Anonymous,
                "has no [Authorize] and no [AllowAnonymous]; authorisation must be explicit (deny by default is a backstop only).");
        }

        var policies = authorize.Select(a => a.Policy ?? string.Empty).Distinct().ToList();
        if (policies.Count != 1
            || authorize.Any(a => !string.IsNullOrEmpty(a.Roles) || !string.IsNullOrEmpty(a.AuthenticationSchemes)))
        {
            return (Access.Anonymous, "uses roles, schemes or several policies; exactly one named policy is allowed.");
        }

        return _policyAccess.TryGetValue(policies[0], out var access)
            ? (access, null)
            : (Access.Anonymous, $"uses the policy '{policies[0]}', which is not one of the four named policies.");
    }

    /// <summary>
    /// The four named policies. The empty name is a bare RequireAuthorization(): only the
    /// Testing probe may use it, and the inventory comparison rejects it for any API endpoint.
    /// </summary>
    private static readonly Dictionary<string, Access> _policyAccess = new(StringComparer.Ordinal)
    {
        [AuthPolicies.AnyUser] = Access.SignedIn,
        [AuthPolicies.Citizen] = Access.Citizen,
        [AuthPolicies.Officer] = Access.Officer,
        [AuthPolicies.Administrator] = Access.Administrator,
        [string.Empty] = Access.AuthenticatedOnly,
    };

    [GeneratedRegex(@"\{(\*{0,2}\w+)(:[^}]*)?\}", RegexOptions.CultureInvariant)]
    private static partial Regex ConstraintRegex();

    private sealed record Expected(string Id, string Method, string Route, Access Access);

    private sealed record Excluded(string Ids, string Description, string[] Contains, string[] WholeWords);

    private sealed record Probe(string Method, string Path, string Ids);

    private sealed record Mapped(string Route, string[] Methods, Access Access, string? AuthProblem)
    {
        public string Key => $"{string.Join("/", Methods)} {Route}";
    }
}
