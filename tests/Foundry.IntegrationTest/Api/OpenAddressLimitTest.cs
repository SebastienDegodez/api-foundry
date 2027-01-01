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
    private const string Presence = "/api/agent-presence";

    [Theory]
    [InlineData("/api/messages")]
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

    [Theory]
    [InlineData("/api/messages")]
    [InlineData("/api/portal/apis/acme-payments/context.md")]
    public async Task A_token_nobody_knows_gives_no_other_measure(string path)
    {
        using var host = new FoundryHost();
        Spend(host, path, Most);

        Assert.Equal(HttpStatusCode.TooManyRequests, await StatusAsync(host, path, "Bearer made-up"));
    }

    // The front of API Foundry MCP asks for every agent, from one address: whoever floods it with a token keeps no other agent out, nor one that
    // has no token yet and is about to be told where to sign in
    [Fact]
    public async Task An_agent_is_told_to_wait_alone_behind_the_front_it_shares()
    {
        using var host = new FoundryHost();
        Spend(host, Presence, Most, "Bearer one-agent");
        Spend(host, Presence, Most);

        Assert.Equal(HttpStatusCode.TooManyRequests, await StatusAsync(host, Presence, "Bearer one-agent"));
        Assert.Equal(HttpStatusCode.NoContent, await StatusAsync(host, Presence, "Bearer another-agent"));
        Assert.Equal(HttpStatusCode.NoContent, await StatusAsync(host, Presence));
    }

    // A caller makes up tokens without end: Foundry keeps no measure for each
    [Fact]
    public void The_measures_of_the_agents_of_an_address_are_counted()
    {
        using var host = new FoundryHost();

        Assert.Contains(Enumerable.Range(0, 257), token => !Acquired(host, Presence, (Most / 2) + 1, "Bearer " + token));
    }

    // The platform reads the probes from one address: a Foundry that tells it to wait is restarted for nothing
    [Fact]
    public void The_probes_of_the_platform_are_never_told_to_wait()
    {
        using var host = new FoundryHost();

        Spend(host, "/q/health/live", Most);
        Spend(host, "/q/health/live", Most);
    }

    private static async Task<HttpStatusCode> StatusAsync(FoundryHost host, string path, string? authorization = null)
    {
        using var client = host.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.TryAddWithoutValidation("Authorization", authorization);
        using var answer = await client.SendAsync(request, TestContext.Current.CancellationToken);
        return answer.StatusCode;
    }

    /// <summary>Counts that many calls of this client at once, rather than making each.</summary>
    private static void Spend(FoundryHost host, string path, int calls, string? authorization = null) => Assert.True(Acquired(host, path, calls, authorization));

    private static bool Acquired(FoundryHost host, string path, int calls, string? authorization)
    {
        var context = new DefaultHttpContext { Request = { Path = path } };
        context.Request.Headers.Authorization = authorization;
        context.SetEndpoint(host.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .Single(route => new RoutePatternMatch(route).Takes(path)));
        using var spent = host.Services.GetRequiredService<IOptions<RateLimiterOptions>>().Value.GlobalLimiter!.AttemptAcquire(context, calls);
        return spent.IsAcquired;
    }

    private sealed record RoutePatternMatch(RouteEndpoint Route)
    {
        internal bool Takes(string path) =>
            new Microsoft.AspNetCore.Routing.Template.TemplateMatcher(new(Route.RoutePattern), new()).TryMatch(path, new()) && Route.Metadata.GetMetadata<Microsoft.AspNetCore.Authorization.IAllowAnonymous>() is not null;
    }
}
