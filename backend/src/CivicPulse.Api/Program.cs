using System.Net;
using CivicPulse.Api.Infrastructure;
using CivicPulse.Api.Middleware;
using CivicPulse.Api.Options;
using CivicPulse.Api.Security;
using CivicPulse.Api.Spa;
using CivicPulse.Api.Startup;
using CivicPulse.Application.Access;
using CivicPulse.Application.Accounts;
using CivicPulse.Application.Administration;
using CivicPulse.Application.Catalogue;
using CivicPulse.Application.Community;
using CivicPulse.Application.Complaints;
using CivicPulse.Application.Evidence;
using CivicPulse.Application.Insights;
using CivicPulse.Domain;
using CivicPulse.Infrastructure.Geocoding;
using CivicPulse.Infrastructure.Locations;
using CivicPulse.Infrastructure.Persistence;
using CivicPulse.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

const long defaultMaxRequestBodyBytes = 1 * 1024 * 1024;

var builder = WebApplication.CreateBuilder(args);

// TRD 24.1 order: appsettings → environment file → user-secrets (Development) → CIVICPULSE_ env → command line.
builder.Configuration.Sources.Clear();
builder.Configuration
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
    .AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json", optional: true, reloadOnChange: false);

if (builder.Environment.IsDevelopment())
{
    builder.Configuration.AddUserSecrets(typeof(Program).Assembly, optional: true);
}

builder.Configuration
    .AddEnvironmentVariables(prefix: "CIVICPULSE_")
    .AddCommandLine(args);

builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = defaultMaxRequestBodyBytes;
});

// TRD 11.2: HTTP redirects to HTTPS on 7080. Testing uses TestServer without TLS.
builder.Services.AddHttpsRedirection(options =>
{
    options.HttpsPort = 7080;
});

builder.Services.AddSingleton<IValidateOptions<SecurityOptions>, CivicPulseOptionsValidator>();
builder.Services.AddSingleton<IValidateOptions<DemoOptions>, CivicPulseOptionsValidator>();

builder.Services.AddOptions<ConnectionStringsOptions>()
    .Bind(builder.Configuration.GetSection(ConnectionStringsOptions.SectionName));
builder.Services.AddOptions<SecurityOptions>()
    .Bind(builder.Configuration.GetSection(SecurityOptions.SectionName))
    .ValidateOnStart();
builder.Services.AddOptions<AdminOptions>()
    .Bind(builder.Configuration.GetSection(AdminOptions.SectionName));
builder.Services.AddOptions<DemoOptions>()
    .Bind(builder.Configuration.GetSection(DemoOptions.SectionName))
    .ValidateOnStart();
builder.Services.AddOptions<GeocoderOptions>()
    .Bind(builder.Configuration.GetSection(GeocoderOptions.SectionName));
builder.Services.AddOptions<MapsOptions>()
    .Bind(builder.Configuration.GetSection(MapsOptions.SectionName));
builder.Services.AddOptions<LocationsOptions>()
    .Bind(builder.Configuration.GetSection(LocationsOptions.SectionName));

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IRandomSource, CryptoRandomSource>();
builder.Services.AddSingleton<MessageCatalogue>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<CivicPulse.Application.Security.ICurrentUser, CurrentUser>();
builder.Services.AddSingleton<CookieWriter>();
builder.Services.AddSingleton<ICsrfGuard, AntiforgeryCsrfGuard>();
builder.Services.AddSingleton<AntiforgeryTokenIssuer>();
builder.Services.AddTransient<CsrfValidationFilter>();
builder.Services.AddTransient<JsonContentTypeFilter>();

builder.Services.AddCivicPulsePersistence();
builder.Services.AddCivicPulseSecurity();
builder.Services.AddCivicPulseLocations();
builder.Services.AddHttpClient(nameof(PhotonGeocoder), (sp, client) =>
    {
        var userAgent = sp.GetRequiredService<IConfiguration>()["Geocoder:UserAgent"];
        client.Timeout = TimeSpan.FromSeconds(7);
        client.DefaultRequestHeaders.UserAgent.ParseAdd(
            string.IsNullOrWhiteSpace(userAgent)
                ? "CivicPulse/1.0 (learning project, localhost)"
                : userAgent);
    })
    .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
    {
        AllowAutoRedirect = false,
        ConnectTimeout = TimeSpan.FromSeconds(5),
        AutomaticDecompression = DecompressionMethods.All,
    });
builder.Services.AddScoped<RegisterCitizen>();
builder.Services.AddScoped<SignIn>();
builder.Services.AddScoped<SignOutSession>();
builder.Services.AddScoped<SetPreferences>();
builder.Services.AddScoped<GetProfile>();
builder.Services.AddScoped<UpdateProfile>();
builder.Services.AddScoped<SupportComplaint>();
builder.Services.AddScoped<CommunityQuery>();
builder.Services.AddScoped<GetCommunityMap>();
builder.Services.AddScoped<GetNearbyFeed>();
builder.Services.AddScoped<GetCommunityIssueSummary>();
builder.Services.AddScoped<GetInsights>();
builder.Services.AddScoped<GetPublicStatistics>();
builder.Services.AddScoped<GetPublicTracking>();
builder.Services.AddScoped<ExportComplaintsCsv>();
builder.Services.AddScoped<GetCatalogue>();
builder.Services.AddScoped<ComplaintAccessPolicy>();
builder.Services.AddScoped<ComplaintLockService>();
builder.Services.AddScoped<FindSimilarComplaints>();
builder.Services.AddScoped<SubmitComplaint>();
builder.Services.AddScoped<RefuseComplaintEdit>();
builder.Services.AddScoped<ListMyComplaints>();
builder.Services.AddScoped<ListMyDeletedComplaints>();
builder.Services.AddScoped<GetComplaintDetail>();
builder.Services.AddScoped<GetEvidenceContent>();
builder.Services.AddScoped<ConfirmComplaint>();
builder.Services.AddScoped<ReopenComplaint>();
builder.Services.AddScoped<SoftDeleteComplaint>();
builder.Services.AddScoped<RestoreComplaint>();
builder.Services.AddScoped<AssignComplaint>();
builder.Services.AddScoped<RejectComplaint>();
builder.Services.AddScoped<StartWorkComplaint>();
builder.Services.AddScoped<PostProgressComplaint>();
builder.Services.AddScoped<ResolveComplaint>();
builder.Services.AddScoped<ListAllComplaints>();
builder.Services.AddScoped<ListAssignedComplaints>();
builder.Services.AddScoped<ListOfficers>();
builder.Services.AddScoped<CreateOfficer>();
builder.Services.AddScoped<SetOfficerEnabled>();
builder.Services.AddScoped<GetAdminDashboard>();
builder.Services.AddScoped<GetOfficerDashboard>();
builder.Services.AddScoped<EnsureAnonymousAccount>();
builder.Services.AddScoped<ReporterIdentity>();
builder.Services.AddScoped<EvidenceService>();
builder.Services.AddSingleton<IAuthorizationMiddlewareResultHandler, ProblemDetailsAuthorizationMiddlewareResultHandler>();

builder.Services.AddAuthentication(SessionAuthenticationHandler.SchemeName)
    .AddScheme<AuthenticationSchemeOptions, SessionAuthenticationHandler>(
        SessionAuthenticationHandler.SchemeName,
        _ => { });
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
    options.AddPolicy(AuthPolicies.Citizen, policy => policy.RequireRole("CITIZEN"));
    options.AddPolicy(AuthPolicies.Officer, policy => policy.RequireRole("OFFICER"));
    options.AddPolicy(AuthPolicies.Administrator, policy => policy.RequireRole("ADMINISTRATOR"));
    options.AddPolicy(
        AuthPolicies.AnyUser,
        policy => policy.RequireRole("CITIZEN", "OFFICER", "ADMINISTRATOR"));
});

builder.Services.AddAntiforgery(options =>
{
    var cookieSecure = builder.Configuration.GetValue("Security:CookieSecure", true);
    options.HeaderName = "X-XSRF-TOKEN";
    options.Cookie.Name = CookieNames.Antiforgery;
    options.Cookie.Path = "/";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Cookie.SecurePolicy = cookieSecure
        ? CookieSecurePolicy.Always
        : CookieSecurePolicy.SameAsRequest;
    options.SuppressXFrameOptionsHeader = true;
});

builder.Services.AddExceptionHandler<ProblemDetailsExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddRequestTimeouts();

builder.Services.AddControllers(options =>
    {
        options.Filters.AddService<CsrfValidationFilter>();
        options.Filters.AddService<JsonContentTypeFilter>();
    })
    .AddJsonOptions(json => JsonConfiguration.Apply(json.JsonSerializerOptions));

builder.Services.Configure<JsonOptions>(options => JsonConfiguration.Apply(options.JsonSerializerOptions));
builder.Services.Configure<Microsoft.AspNetCore.Http.Json.JsonOptions>(options =>
    JsonConfiguration.Apply(options.SerializerOptions));

builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.SuppressModelStateInvalidFilter = true;
});

var app = builder.Build();

var (spaTemplate, wwwrootProvider) = await StartupSequence.RunAsync(app);

if (!app.Environment.IsEnvironment("Testing"))
{
    app.UseHttpsRedirection();
}

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseExceptionHandler();
app.UseRequestTimeouts();
app.UseMiddleware<SecurityHeadersMiddleware>();

if (wwwrootProvider is not null)
{
    app.UseStaticFiles(new StaticFileOptions
    {
        FileProvider = wwwrootProvider,
        RequestPath = string.Empty,
        OnPrepareResponse = static ctx =>
        {
            // Hashed SPA assets are immutable; entry HTML is never served here.
            ctx.Context.Response.Headers.CacheControl = "public,max-age=31536000,immutable";
        },
    });
}

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
SpaEntryPageEndpoint.Map(app, spaTemplate);

// Testing-only probe for session-handler integration (IMP-070). Not mapped outside Testing.
if (app.Environment.IsEnvironment("Testing"))
{
    app.MapGet(
            "/api/v1/__session-probe",
            (HttpContext context) => context.User.Identity?.IsAuthenticated == true
                ? Results.Text("authenticated")
                : Results.Unauthorized())
        .RequireAuthorization();
}

await app.RunAsync();

public partial class Program;
