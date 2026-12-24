using System.Net;
using CivicPulse.Api.Errors;
using CivicPulse.Api.Json;
using CivicPulse.Api.Middleware;
using CivicPulse.Api.Security;
using CivicPulse.Api.Spa;
using CivicPulse.Api.Startup;
using CivicPulse.Application;
using CivicPulse.Domain;
using CivicPulse.Infrastructure.Configuration;
using CivicPulse.Infrastructure.Geocoding;
using CivicPulse.Infrastructure.Imaging;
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

builder.Services.AddSingleton(sp =>
    new OptionsStartupValidator(sp.GetRequiredService<IHostEnvironment>().EnvironmentName));
builder.Services.AddSingleton<IValidateOptions<SecurityOptions>>(static sp =>
    sp.GetRequiredService<OptionsStartupValidator>());
builder.Services.AddSingleton<IValidateOptions<DemoOptions>>(static sp =>
    sp.GetRequiredService<OptionsStartupValidator>());

builder.Services.AddOptions<ConnectionStringsOptions>()
    .BindConfiguration(ConnectionStringsOptions.SectionName)
    .ValidateOnStart();
builder.Services.AddOptions<SecurityOptions>()
    .BindConfiguration(SecurityOptions.SectionName)
    .ValidateOnStart();
builder.Services.AddOptions<AdminOptions>()
    .BindConfiguration(AdminOptions.SectionName)
    .ValidateOnStart();
builder.Services.AddOptions<DemoOptions>()
    .BindConfiguration(DemoOptions.SectionName)
    .ValidateOnStart();
builder.Services.AddOptions<GeocoderOptions>()
    .BindConfiguration(GeocoderOptions.SectionName)
    .ValidateOnStart();
builder.Services.AddOptions<MapsOptions>()
    .BindConfiguration(MapsOptions.SectionName)
    .ValidateOnStart();
builder.Services.AddOptions<LocationsOptions>()
    .BindConfiguration(LocationsOptions.SectionName)
    .ValidateOnStart();

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IRandomSource, CryptoRandomSource>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<CivicPulse.Application.Security.ICurrentUser, CurrentUser>();
builder.Services.AddSingleton<CookieWriter>();
builder.Services.AddSingleton<ICsrfGuard, AntiforgeryCsrfGuard>();
builder.Services.AddSingleton<AntiforgeryTokenIssuer>();
builder.Services.AddTransient<CsrfValidationFilter>();
builder.Services.AddTransient<JsonContentTypeFilter>();

builder.Services.AddCivicPulseApplication();
builder.Services.AddCivicPulsePersistence();
builder.Services.AddCivicPulseSecurity();
builder.Services.AddCivicPulseLocations();
builder.Services.AddCivicPulseImaging();
builder.Services.AddHttpClient(nameof(PhotonGeocoder), (sp, client) =>
    {
        var userAgent = sp.GetRequiredService<IOptions<GeocoderOptions>>().Value.UserAgent;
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
app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseExceptionHandler();
app.UseRequestTimeouts();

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
app.UseMiddleware<UnknownApiNotFoundMiddleware>();
app.UseAuthorization();
app.MapControllers();
SpaEntryPageEndpoint.Map(app, spaTemplate, wwwrootProvider);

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
