using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The liveness and readiness probes as the Helm chart reads them: <c>{"status":"UP"}</c> in JSON on every path, and
/// <c>DOWN</c> with 503 on a path one of whose checks fails.
/// </summary>
public sealed class ProbesTest(FoundryHost factory) : IClassFixture<FoundryHost>
{
    [Theory]
    [InlineData("/q/health")]
    [InlineData("/q/health/live")]
    [InlineData("/q/health/ready")]
    [InlineData("/q/health/started")]
    public async Task Answers_up_on_every_probe_path(string path)
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(path, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("""{"status":"UP","checks":[]}""", await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Answers_down_with_503_on_a_path_one_of_whose_checks_fails()
    {
        using var host = new NotReadyHost();
        using var client = host.CreateClient();

        using var ready = await client.GetAsync("/q/health/ready", TestContext.Current.CancellationToken);
        using var live = await client.GetAsync("/q/health/live", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, ready.StatusCode);
        Assert.Equal("""{"status":"DOWN","checks":[]}""", await ready.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Equal(HttpStatusCode.OK, live.StatusCode);
    }

    /// <summary>The host with one more readiness check, which fails.</summary>
    private sealed class NotReadyHost : FoundryHost
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureTestServices(services => services.AddHealthChecks().AddCheck("not-ready", () => HealthCheckResult.Unhealthy(), ["ready"]));
        }
    }
}
