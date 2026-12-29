using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Foundry.Domain.Access;
using Foundry.Infrastructure.Access;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;

namespace Foundry.IntegrationTest.Api;

/// <summary>How often one caller may change something through the HTTP API: 600 times in a minute of the clock, their reads and everyone else's calls left alone.</summary>
public sealed class WriteLimitApiTest : IDisposable
{
    private const int Most = 600;
    private const string Unknown = "/api/proposals/unknown/approval";
    private const string Score = "/api/portal/agents/contract-score";
    private const string Issuer = "https://id.acme.example";
    private const string Policy = "\"writes\";q=600;w=60";

    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2027, 1, 12, 9, 0, 40, TimeSpan.Zero));
    private readonly ClockedHost host;

    public WriteLimitApiTest()
    {
        host = new ClockedHost(clock);
    }

    public void Dispose() => host.Dispose();

    [Fact]
    public async Task Each_change_says_what_is_left_and_past_the_limit_the_caller_waits_alone()
    {
        var first = await SendAsync("karim", HttpMethod.Post, Unknown);
        await Parallel.ForEachAsync(Enumerable.Range(1, Most - 1), Stop, async (_, _) => await SendAsync("karim", HttpMethod.Post, Unknown));

        clock.Advance(TimeSpan.FromSeconds(5));
        var full = await SendAsync("karim", HttpMethod.Post, Unknown);
        var read = await SendAsync("karim", HttpMethod.Get, "/api/proposals/open");
        var other = await SendAsync("ines", HttpMethod.Post, Unknown);
        clock.Advance(full.Wait);
        var next = await SendAsync("karim", HttpMethod.Post, Unknown);

        Assert.Equal((HttpStatusCode.NotFound, Policy, "\"writes\";a=599;w=20"), (first.Status, first.Policy, first.Left));
        Assert.Equal((HttpStatusCode.TooManyRequests, "TooManyRequests", Policy, "\"writes\";a=0;w=15"), (full.Status, full.Reason, full.Policy, full.Left));
        Assert.Equal(TimeSpan.FromSeconds(15), full.Wait);
        Assert.Equal((HttpStatusCode.OK, null), (read.Status, read.Policy));
        Assert.Equal((HttpStatusCode.NotFound, "\"writes\";a=599;w=15"), (other.Status, other.Left));
        Assert.Equal((HttpStatusCode.NotFound, "\"writes\";a=599;w=60"), (next.Status, next.Left));
    }

    // An agent in a loop leaves its person their own changes, and the other agents theirs (A6.5).
    [Fact]
    public async Task The_calls_of_an_agent_are_counted_apart_from_those_of_its_person()
    {
        PersonAgent agent = new(new PersonId(Issuer, "karim"), AgentClient.Named("claude-code")!);
        AgentJournal journal = new(host.Services.GetRequiredService<IAgentLines>());
        await journal.RecordAsync(new RoleDecisionId(Guid.NewGuid()), agents => agents.Present(agent, clock.GetUtcNow()), Stop);
        await journal.RecordAsync(
            new RoleDecisionId(Guid.NewGuid()), agents => agents.Answer(agent, AgentAnswer.Connection(new AgentRights(new TokenScope(new("payments-team"), TokenAbility.Reading), null)), new RoleTrace("Karim", clock.GetUtcNow())), Stop);
        var named = AgentReference.Of(agent).Text;

        await SendAsync("karim", HttpMethod.Post, Score, named);
        var second = await SendAsync("karim", HttpMethod.Post, Score, named);
        var person = await SendAsync("karim", HttpMethod.Post, Unknown);

        Assert.Equal(("\"writes\";a=598;w=20", "\"writes\";a=599;w=20"), (second.Left, person.Left));
    }

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    private async Task<Answer> SendAsync(string person, HttpMethod method, string route, string? agent = null)
    {
        using var client = host.CreateClient();
        using var request = Proposals.Request(method, route);
        request.Headers.Add(TestIdentity.SubjectHeader, person);
        request.Headers.Add(TestIdentity.IssuerHeader, Issuer);
        if (agent is not null)
        {
            request.Headers.Add("X-Foundry-Agent", agent);
        }

        using var response = await client.SendAsync(request, Stop);
        var body = response.IsSuccessStatusCode ? default : await response.Content.ReadFromJsonAsync<JsonElement>(Stop);
        return new Answer(response.StatusCode, Header(response, "RateLimit-Policy"), Header(response, "RateLimit"), response.Headers.RetryAfter?.Delta ?? TimeSpan.Zero,
            response.IsSuccessStatusCode ? null : Proposals.Refusal(body));
    }

    private static string? Header(HttpResponseMessage response, string name) => response.Headers.TryGetValues(name, out var values) ? string.Join(", ", values) : null;

    private sealed record Answer(HttpStatusCode Status, string? Policy, string? Left, TimeSpan Wait, string? Reason);

    private sealed class ClockedHost(FakeTimeProvider clock) : FoundryHost
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureTestServices(services => services.Replace(ServiceDescriptor.Singleton<TimeProvider>(clock)));
        }
    }
}
