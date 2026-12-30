using System.Net;
using System.Net.Http.Headers;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Access;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The addresses open to anyone, called by an agent or with a personal token (PRD-access, A6.1, A6.5): those that show more to who is signed in
/// ask what every other route asks, the others answer as before.
/// </summary>
public sealed class AgentPublicPagesApiTest : IDisposable
{
    private const string Index = "/llms.txt";
    private const string Context = "/api/portal/apis/cart-api/context.md";

    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("foundry-agent-public-pages-");
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2027, 1, 12, 9, 0, 0, TimeSpan.Zero));
    private readonly PersonalTokenHost host;

    public AgentPublicPagesApiTest()
    {
        host = new PersonalTokenHost(PersonalTokenHost.StorageIn(folder.FullName, "file"), clock);
    }

    public void Dispose()
    {
        host.Dispose();
        folder.Delete(recursive: true);
    }

    [Theory]
    [InlineData(Index)]
    [InlineData(Context)]
    public async Task An_agent_whose_person_left_its_space_no_longer_reads_what_only_who_is_signed_in_reads(string page)
    {
        await host.HoldCatalogueAsync();
        await host.GiveAsync(SpaceRole.Reader);
        var agent = await ConnectedAsync();

        var (before, _, _) = await AskAsync(page, agent);
        await host.GiveAsync(null);
        var (after, refusal, _) = await AskAsync(page, agent);
        var (person, _, _) = await host.AsKarimAsync(HttpMethod.Get, page);

        Assert.NotEqual(HttpStatusCode.Forbidden, before);
        Assert.Equal((HttpStatusCode.Forbidden, "AgentSpaceClosed"), (after, Proposals.Refusal(refusal)));
        Assert.Equal(before, person);
    }

    // These say the same to everyone, or to an agent what they say to no one: nothing is asked of who calls.
    [Theory]
    [InlineData("/api/messages", HttpStatusCode.OK)]
    [InlineData("/q/health/live", HttpStatusCode.OK)]
    [InlineData("/api/agent-presence", HttpStatusCode.NoContent)]
    public async Task An_address_that_shows_no_more_to_who_is_signed_in_answers_an_agent_whose_person_left_its_space(string page, HttpStatusCode expected)
    {
        await host.GiveAsync(null);

        var (status, _, _) = await AskAsync(page, await ConnectedAsync());

        Assert.Equal(expected, status);
    }

    [Fact]
    public async Task A_personal_token_reads_at_an_address_open_to_anyone_what_anyone_reads()
    {
        await host.HoldCatalogueAsync();
        await host.GiveAsync(SpaceRole.Reader);
        var token = await host.CreateAsync("reading");

        Assert.Equal(await ReadAsync(Index, null), await ReadAsync(Index, token));
        Assert.Equal(await ReadAsync(Context, null), await ReadAsync(Context, token));
    }

    private async Task<(HttpStatusCode, string)> ReadAsync(string page, string? token)
    {
        using var client = host.CreateClient();
        client.DefaultRequestHeaders.Authorization = token is null ? null : new AuthenticationHeaderValue("Bearer", token);
        using var response = await client.GetAsync(page, Stop);
        return (response.StatusCode, await response.Content.ReadAsStringAsync(Stop));
    }

    private Task<(HttpStatusCode Status, System.Text.Json.JsonElement Body, string? Cache)> AskAsync(string page, string agent) =>
        host.AsKarimAsync(HttpMethod.Get, page, null, "paiements", ("X-Foundry-Agent", agent));

    /// <summary>The name of the agent Karim connected for checkout, to read.</summary>
    private async Task<string> ConnectedAsync()
    {
        PersonAgent agent = new(new PersonId("https://id.acme.example", "karim"), AgentClient.Named("claude-code")!);
        AgentJournal journal = new(host.Services.GetRequiredService<IAgentLines>());
        await journal.RecordAsync(new RoleDecisionId(Guid.NewGuid()), agents => agents.Present(agent, clock.GetUtcNow()), Stop);
        await journal.RecordAsync(new RoleDecisionId(Guid.NewGuid()),
            agents => agents.Answer(agent, AgentAnswer.Connection(new AgentRights(new TokenScope(new TeamSpaceId("checkout"), TokenAbility.Reading), null)), new RoleTrace("Karim", clock.GetUtcNow())), Stop);
        return AgentReference.Of(agent).Text;
    }

    private static CancellationToken Stop => TestContext.Current.CancellationToken;
}
