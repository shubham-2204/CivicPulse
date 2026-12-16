using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CivicPulse.IntegrationTests.Infrastructure;

/// <summary>WebApplicationFactory skeleton (IMP-046). Database wiring arrives in Phase 2.</summary>
public sealed class CivicPulseApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
    }
}
