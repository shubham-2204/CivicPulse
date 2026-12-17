using CivicPulse.Api.Infrastructure;
using CivicPulse.Api.Middleware;
using CivicPulse.Api.Options;
using CivicPulse.Domain;
using CivicPulse.Infrastructure.Persistence;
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

var defaultConnection = builder.Configuration.GetConnectionString("Default") ?? string.Empty;
builder.Services.AddCivicPulsePersistence(defaultConnection);

builder.Services.AddExceptionHandler<ProblemDetailsExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.AddControllers()
    .AddJsonOptions(options => JsonConfiguration.Apply(options.JsonSerializerOptions));

builder.Services.Configure<JsonOptions>(options => JsonConfiguration.Apply(options.JsonSerializerOptions));
builder.Services.Configure<Microsoft.AspNetCore.Http.Json.JsonOptions>(options =>
    JsonConfiguration.Apply(options.SerializerOptions));

builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.SuppressModelStateInvalidFilter = true;
});

var app = builder.Build();

await StartupMigration.ApplyAsync(app.Services, app.Environment.EnvironmentName);

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseExceptionHandler();
app.MapControllers();

await app.RunAsync();

public partial class Program;
