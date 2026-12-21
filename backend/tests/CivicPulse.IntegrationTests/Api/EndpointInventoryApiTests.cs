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
/// Endpoint inventory (TRD 27.4, TRD 9.2, TRD 9.14, SC-E-03, TR-16, IMP-167). The running
/// application's real endpoint table is compared with the 45 endpoints of TRD 9.2, so an endpoint that
/// is added, renamed, removed or left without authorisation fails here, and no endpoint exists for
/// an excluded item (EX-01 to EX-15, PERM-43 to PERM-48).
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

    /// <summary>The endpoint overview of TRD 9.2: id, method, route and access, in document order.</summary>
    private static readonly Expected[] _inventory =
    [
        new("API-01", "GET", "/api/v1/health", Access.Anonymous),
        new("API-02", "GET", "/api/v1/session", Access.Anonymous),
        new("API-03", "POST", "/api/v1/auth/register", Access.Anonymous),
        new("API-04", "POST", "/api/v1/auth/login", Access.Anonymous),
        new("API-05", "POST", "/api/v1/auth/logout", Access.Anonymous),
        new("API-06", "PUT", "/api/v1/preferences", Access.Anonymous),
        new("API-07", "GET", "/api/v1/catalogue", Access.Anonymous),
        new("API-08", "GET", "/api/v1/zones", Access.Anonymous),
        new("API-09", "GET", "/api/v1/public/statistics", Access.Anonymous),
        new("API-10", "GET", "/api/v1/public/tracking/{reference}", Access.Anonymous),
        new("API-11", "GET", "/api/v1/profile", Access.SignedIn),
        new("API-12", "PUT", "/api/v1/profile", Access.SignedIn),
        new("API-13", "GET", "/api/v1/locations/localities", Access.SignedIn),
        new("API-14", "GET", "/api/v1/locations/search", Access.SignedIn),
        new("API-15", "GET", "/api/v1/locations/reverse", Access.SignedIn),
        new("API-16", "GET", "/api/v1/complaints/similar", Access.Citizen),
        new("API-17", "POST", "/api/v1/complaints", Access.Citizen),
        new("API-18", "PUT", "/api/v1/complaints/{id}", Access.Citizen),
        new("API-19", "GET", "/api/v1/me/complaints", Access.Citizen),
        new("API-20", "GET", "/api/v1/me/complaints/deleted", Access.Citizen),
        new("API-21", "GET", "/api/v1/officer/complaints", Access.Officer),
        new("API-22", "GET", "/api/v1/admin/complaints", Access.Administrator),
        new("API-23", "GET", "/api/v1/complaints/{id}", Access.SignedIn),
        new("API-24", "GET", "/api/v1/complaints/{id}/evidence/{evidenceId}", Access.SignedIn),
        new("API-25", "POST", "/api/v1/complaints/{id}/assign", Access.Administrator),
        new("API-26", "POST", "/api/v1/complaints/{id}/reject", Access.Administrator),
        new("API-27", "POST", "/api/v1/complaints/{id}/start", Access.Officer),
        new("API-28", "POST", "/api/v1/complaints/{id}/progress", Access.Officer),
        new("API-29", "POST", "/api/v1/complaints/{id}/resolve", Access.Officer),
        new("API-30", "POST", "/api/v1/complaints/{id}/confirm", Access.Citizen),
        new("API-31", "POST", "/api/v1/complaints/{id}/reopen", Access.Citizen),
        new("API-32", "POST", "/api/v1/complaints/{id}/delete", Access.Citizen),
        new("API-33", "POST", "/api/v1/complaints/{id}/restore", Access.Citizen),
        new("API-34", "GET", "/api/v1/community/map", Access.SignedIn),
        new("API-35", "GET", "/api/v1/community/feed", Access.SignedIn),
        new("API-36", "GET", "/api/v1/community/issues/{id}", Access.SignedIn),
        new("API-37", "POST", "/api/v1/community/issues/{id}/support", Access.Citizen),
        new("API-38", "GET", "/api/v1/insights", Access.SignedIn),
        new("API-39", "GET", "/api/v1/admin/dashboard", Access.Administrator),
        new("API-40", "GET", "/api/v1/officer/dashboard", Access.Officer),
        new("API-41", "GET", "/api/v1/exports/complaints.csv", Access.SignedIn),
        new("API-42", "GET", "/api/v1/admin/officers", Access.Administrator),
        new("API-43", "POST", "/api/v1/admin/officers", Access.Administrator),
        new("API-44", "POST", "/api/v1/admin/officers/{id}/enable", Access.Administrator),
        new("API-45", "POST", "/api/v1/admin/officers/{id}/disable", Access.Administrator),
    ];

    /// <summary>
    /// Endpoints that exist only when the host runs in the Testing environment (Program.cs maps them
    /// only there); each must still require authorisation. Anything else beyond the inventory fails.
    /// </summary>
    private static readonly string[] _testingOnly = ["GET /api/v1/__session-probe"];

    /// <summary>The SPA entry routes of TRD 11.5; they are not API endpoints and serve GET and HEAD anonymously.</summary>
    private static readonly string[] _spaEntryRoutes = ["/", "/{**path}"];

    /// <summary>
    /// Items that have no endpoint (TRD 9.14, PRD 6.2). A mapped route whose words contain any
    /// fragment fails; whole-word fragments match a complete route word.
    /// </summary>
    private static readonly Excluded[] _excluded =
    [
        new("EX-01", "notifications, e-mail, SMS, push", ["notif", "mail", "sms", "whatsapp", "push", "inbox", "subscri"], []),
        new("EX-02", "escalation, schedules, reminders, background jobs", ["escalat", "schedul", "remind", "timer"], ["job", "jobs"]),
        new("EX-03, PERM-43, PERM-44", "department, category and SLA administration", ["department", "categor", "target", "sla"], []),
        new("EX-04, PERM-45", "officer edit, officer reset", ["reset", "password", "passwd"], []),
        new("EX-05", "password change, verification, MFA, lock-out, throttling", ["verif", "otp", "mfa", "lockout", "unlock", "throttl", "ratelimit", "rate-limit"], []),
        new("EX-06, PERM-48", "appeal, automatic closing", ["appeal", "autoclose", "auto-close"], []),
        new("EX-07, PERM-46", "administrative audit viewer", ["audit", "administration", "admin-event"], ["events", "event"]),
        new("EX-08", "chat and comments", ["chat", "comment", "message"], []),
        new("EX-09", "reports, trends, performance, balancing", ["trend", "perform", "complian", "balanc"], ["reports", "report"]),
        new("EX-10", "multi-city", ["tenant", "cities"], ["city"]),
        new("EX-11", "merging linked complaints", ["merge", "linked"], []),
        new("EX-12, PERM-47", "withdraw support, change anonymity, hard delete", ["withdraw", "unsupport", "anonymity", "hard", "purge", "permanent", "destroy"], []),
        new("EX-13", "AI functions", ["predict", "classif", "chatbot", "autotag", "summar"], ["ai", "llm", "gpt"]),
        new("EX-14", "account deletion, erasure, personal-data export", ["account", "erase", "erasure", "gdpr", "personal"], []),
        new("EX-15", "container or cloud hosting", ["docker", "kubernetes", "render", "deploy"], []),
        new("KL-24 (key rotation)", "key rotation", ["rotat"], []),
    ];

    /// <summary>Requests (as a signed-in citizen) to items that must not exist: 404 or 405, never 2xx, 401 or 403.</summary>
    private static readonly Probe[] _probes =
    [
        new("POST", "/api/v1/notifications", "EX-01"),
        new("POST", "/api/v1/auth/forgot-password", "EX-05"),
        new("POST", "/api/v1/auth/reset-password", "EX-05"),
        new("POST", "/api/v1/profile/password", "EX-05"),
        new("POST", "/api/v1/auth/verify-email", "EX-05"),
        new("POST", "/api/v1/complaints/1/escalate", "EX-02"),
        new("POST", "/api/v1/admin/departments", "EX-03, PERM-43"),
        new("PUT", "/api/v1/admin/categories/1", "EX-03, PERM-44"),
        new("DELETE", "/api/v1/admin/departments/1", "EX-03, PERM-44"),
        new("PUT", "/api/v1/admin/officers/1", "EX-04, PERM-45"),
        new("PATCH", "/api/v1/admin/officers/1", "EX-04, PERM-45"),
        new("DELETE", "/api/v1/admin/officers/1", "EX-04, PERM-45"),
        new("GET", "/api/v1/admin/audit", "EX-07, PERM-46"),
        new("GET", "/api/v1/admin/events", "EX-07, PERM-46"),
        new("POST", "/api/v1/complaints/1/hard-delete", "PERM-47"),
        new("POST", "/api/v1/complaints/1/appeal", "EX-06, PERM-48"),
        new("POST", "/api/v1/complaints/1/comments", "EX-08"),
        new("POST", "/api/v1/complaints/1/merge", "EX-11"),
        new("POST", "/api/v1/complaints/1/anonymity", "EX-12"),
        new("DELETE", "/api/v1/community/issues/1/support", "EX-12"),
        new("DELETE", "/api/v1/profile", "EX-14"),
        new("GET", "/api/v1/me/export", "EX-14"),
        new("GET", "/api/v1/exports/personal-data.csv", "EX-14"),
    ];

    private readonly DatabaseFixture _fixture;

    public EndpointInventoryApiTests(DatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait("Req", "SC-E-03")]
    [Trait("Req", "TR-16")]
    public void Inventory_table_is_the_45_endpoints_of_the_endpoint_overview()
    {
        Assert.Equal(45, _inventory.Length);
        Assert.Equal(
            Enumerable.Range(1, 45).Select(n => $"API-{n:00}"),
            _inventory.Select(e => e.Id));
        Assert.Equal(45, _inventory.Select(e => $"{e.Method} {e.Route}").Distinct().Count());
    }

    [Fact]
    [Trait("Req", "SC-E-03")]
    [Trait("Req", "TR-16")]
    [Trait("Req", "API-01")]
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
            "The mapped /api endpoints differ from TRD 9.2."
            + $"{Environment.NewLine}Not in the inventory: {Join(unexpected)}"
            + $"{Environment.NewLine}Missing from the application: {Join(missing)}"
            + $"{Environment.NewLine}Mapped twice: {Join(duplicates)}");

        Assert.Equal(45, api.Count);
    }

    [Fact]
    [Trait("Req", "SC-E-03")]
    [Trait("Req", "TR-16")]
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
    [Trait("Req", "SC-E-03")]
    [Trait("Req", "TR-16")]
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
                    $"{expected.Id} {endpoint.Key}: access is {endpoint.Access}, TRD 9.2 says {expected.Access}.");
            }
        }

        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }

    [Fact]
    [Trait("Req", "SC-E-03")]
    [Trait("Req", "PERM-47")]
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
    [Trait("Req", "SC-E-03")]
    [Trait("Req", "EX-01")]
    [Trait("Req", "EX-15")]
    [Trait("Req", "PERM-43")]
    [Trait("Req", "PERM-48")]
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

        // The only export is the caller's own complaint CSV (API-41); the only officer writes are create, enable, disable.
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
    [Trait("Req", "SC-E-03")]
    [Trait("Req", "PERM-47")]
    [Trait("Req", "PERM-48")]
    public async Task Excluded_items_are_not_reachable_over_http()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();

        // Anonymous callers get the deny-by-default 401 for any unsafe request (fallback policy,
        // TRD 10.3), so absence is proved as a signed-in citizen, whose request reaches routing.
        using var visitor = factory.CreateClient(new() { HandleCookies = true });
        using (var denied = await visitor.PostAsync(
                   "/api/v1/notifications", content: null, TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.Unauthorized, denied.StatusCode);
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
            return (Access.Anonymous, "uses roles, schemes or several policies; TRD 10.3 allows exactly one named policy.");
        }

        return _policyAccess.TryGetValue(policies[0], out var access)
            ? (access, null)
            : (Access.Anonymous, $"uses the policy '{policies[0]}', which is not one of the four of TRD 10.3.");
    }

    /// <summary>
    /// The four named policies of TRD 10.3. The empty name is a bare RequireAuthorization(): only the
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
