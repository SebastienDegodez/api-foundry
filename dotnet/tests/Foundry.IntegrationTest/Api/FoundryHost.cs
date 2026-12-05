using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The Api host in process, its OTLP receiver on ports the system picks (Java's <c>%test.foundry.otlp.*.port=0</c>), so
/// that no test run depends on 4317 and 4318 being free.
/// </summary>
public class FoundryHost : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.UseSetting("foundry:otlp:http:port", "0");
        builder.UseSetting("foundry:otlp:grpc:port", "0");
    }
}
