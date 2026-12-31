using System.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// What anyone may ask of the API without signing in: 60,000 calls a minute for one client, as many as the front of API Foundry MCP makes for a
/// hundred agents at their own limit, then it is told to wait; what a person asks once signed in is answered still.
/// </summary>
public sealed class OpenAddressLimitTest
{
    private const int Most = 60_000;

    [Theory]
    [InlineData("/api/messages")]
    [InlineData("/api/agent-presence")]
    [InlineData("/api/portal/apis/acme-payments/context.md")]
    public async Task A_client_that_asks_without_end_is_told_to_wait_and_keeps_what_it_asks_signed_in(string path)
    {
        using var host = new FoundryHost();
        using var client = host.CreateClient();
        Spend(host, path, Most - 1);

        using var last = await client.GetAsync(path, TestContext.Current.CancellationToken);
        using var refused = await client.GetAsync(path, TestContext.Current.CancellationToken);
        using var signedIn = await host.SendAsync(HttpMethod.Get, "/api/traffic", "checkout-team");

        Assert.NotEqual(HttpStatusCode.TooManyRequests, last.StatusCode);
        await refused.AssertRefusedAsync(HttpStatusCode.TooManyRequests, "TooManyRequests");
        Assert.InRange(refused.Headers.RetryAfter!.Delta!.Value, TimeSpan.FromSeconds(1), TimeSpan.FromMinutes(1));
        Assert.Equal(HttpStatusCode.OK, signedIn.StatusCode);
    }

    // The front of API Foundry MCP asks for every agent, from one address: whoever floods it keeps nobody else out
    [Fact]
    public async Task An_agent_is_still_answered_when_another_caller_of_the_same_front_is_told_to_wait()
    {
        using var host = new FoundryHost();
        using var client = host.CreateClient();
        Spend(host, "/api/agent-presence", Most);
        using var agent = new HttpRequestMessage(HttpMethod.Get, "/api/agent-presence");
        agent.Headers.TryAddWithoutValidation("Authorization", "Bearer one-agent");

        using var refused = await client.GetAsync("/api/agent-presence", TestContext.Current.CancellationToken);
        using var answered = await client.SendAsync(agent, TestContext.Current.CancellationToken);

        Assert.Equal((HttpStatusCode.TooManyRequests, HttpStatusCode.NoContent), (refused.StatusCode, answered.StatusCode));
    }

    // The platform reads the probes from one address: a Foundry that tells it to wait is restarted for nothing
    [Fact]
    public void The_probes_of_the_platform_are_never_told_to_wait()
    {
        using var host = new FoundryHost();

        Spend(host, "/q/health/live", Most);
        Spend(host, "/q/health/live", Most);
    }

    /// <summary>Counts that many calls of this client at once, rather than making each.</summary>
    private static void Spend(FoundryHost host, string path, int calls)
    {
        var context = new DefaultHttpContext { Request = { Path = path } };
        context.SetEndpoint(host.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .Single(route => new RoutePatternMatch(route).Takes(path)));
        using var spent = host.Services.GetRequiredService<IOptions<RateLimiterOptions>>().Value.GlobalLimiter!.AttemptAcquire(context, calls);
        Assert.True(spent.IsAcquired);
    }

    private sealed record RoutePatternMatch(RouteEndpoint Route)
    {
        internal bool Takes(string path) =>
            new Microsoft.AspNetCore.Routing.Template.TemplateMatcher(new(Route.RoutePattern), new()).TryMatch(path, new()) && Route.Metadata.GetMetadata<Microsoft.AspNetCore.Authorization.IAllowAnonymous>() is not null;
    }
}
