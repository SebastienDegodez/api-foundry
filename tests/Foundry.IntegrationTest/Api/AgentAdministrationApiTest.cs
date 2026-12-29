using System.Net;
using System.Text.Json;
using Foundry.Domain.Access;
using Foundry.Infrastructure.Access;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// An agent its person lets administer (PRD-access, A6.8), through the HTTP API and on two replicas: one API or the roles of one team space, until a day, and no token whatever
/// it was given. Karim administers checkout, which owns cart-api, and paiements.
/// </summary>
public sealed class AgentAdministrationApiTest : IDisposable
{
    private const string Agent = "X-Foundry-Agent";
    private const string CartVisibility = "/api/portal/apis/cart-api/visibility";
    private const string CheckoutRoles = "/api/admin/team-spaces/checkout/roles";
    private const string Lina = "?kind=person&name=lina@acme.example";

    private static readonly PersonAgent Claude = new(new PersonId("https://id.acme.example", "karim"), AgentClient.Named("claude-code")!);
    private static readonly string Administration = $"/api/agents/{AgentReference.Of(Claude).Text}/administration";
    private static readonly object LinaReads = new { kind = "person", name = "lina@acme.example", role = "reader" };

    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("foundry-agent-administration-");
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2027, 1, 12, 9, 0, 0, TimeSpan.Zero));
    private readonly List<PersonalTokenHost> replicas = [];

    public void Dispose()
    {
        replicas.ForEach(replica => replica.Dispose());
        folder.Delete(recursive: true);
    }

    [Theory]
    [InlineData("file")]
    [InlineData("sqlite")]
    public async Task An_agent_manages_the_only_API_it_was_given_until_its_last_day(string mode)
    {
        var (first, second) = (await StartedAsync(mode), await StartedAsync(mode));
        await ConnectAsync(first, new { client = "claude-code", space = "checkout", administration = new { charge = "api", api = "cart-api" } });

        var (_, mine, _) = await first.AsKarimAsync(HttpMethod.Get, "/api/my-agents");
        var (hidden, visibility) = await AsAgentAsync(second, HttpMethod.Put, CartVisibility, new { visibility = "private" });
        var (read, _) = await AsAgentAsync(second, HttpMethod.Get, "/api/portal/apis/cart-api/calendar");
        var (published, notTheInstance) = await AsAgentAsync(second, HttpMethod.Put, CartVisibility, new { visibility = "public" });
        var (other, notGiven) = await AsAgentAsync(second, HttpMethod.Put, "/api/portal/apis/payments-api/visibility", new { visibility = "private" });
        var (members, notItsMembers) = await AsAgentAsync(second, HttpMethod.Get, CheckoutRoles);
        var (roles, notTheRoles) = await AsAgentAsync(second, HttpMethod.Put, CheckoutRoles, LinaReads);
        clock.SetUtcNow(new DateTimeOffset(2027, 1, 20, 0, 0, 0, TimeSpan.Zero));
        var (late, over) = await AsAgentAsync(second, HttpMethod.Put, CartVisibility, new { visibility = "internal" });

        Assert.Equal("""{"api":"cart-api","lastDay":"2027-01-19"}""", mine.GetProperty("agents")[0].GetProperty("rights").GetProperty("administration").GetRawText());
        Assert.Equal((HttpStatusCode.OK, "private"), (hidden, visibility.GetProperty("visibility").GetString()));
        Assert.Equal(HttpStatusCode.OK, read);
        Assert.Equal((HttpStatusCode.Forbidden, "NotAnAdministrator"), (published, Proposals.Refusal(notTheInstance)));
        Assert.Equal((HttpStatusCode.Forbidden, "VisibilityReservedToOwnerTeam"), (other, Proposals.Refusal(notGiven)));
        Assert.Equal((HttpStatusCode.Forbidden, "AgentMayNotAdminister"), (members, Proposals.Refusal(notItsMembers)));
        Assert.Equal((HttpStatusCode.Forbidden, "MembersManagementMissing"), (roles, Proposals.Refusal(notTheRoles)));
        Assert.Equal((HttpStatusCode.Forbidden, "AgentMayNotAdminister"), (late, Proposals.Refusal(over)));
    }

    [Fact]
    public async Task An_agent_manages_the_roles_it_was_given_and_nothing_more_once_they_are_taken_back()
    {
        var (first, second) = (await StartedAsync("file"), await StartedAsync("file"));
        await ConnectAsync(first, new { client = "claude-code", space = "checkout" });

        var (before, nothing) = await AsAgentAsync(second, HttpMethod.Get, CheckoutRoles);
        var (given, _, _) = await first.AsKarimAsync(HttpMethod.Put, Administration, new { charge = "roles", days = 30 });
        var (decided, roles) = await AsAgentAsync(second, HttpMethod.Put, CheckoutRoles, LinaReads);
        var (elsewhere, notItsSpace) = await AsAgentAsync(second, HttpMethod.Put, "/api/admin/team-spaces/paiements/roles", LinaReads);
        var (api, notTheApi) = await AsAgentAsync(second, HttpMethod.Put, CartVisibility, new { visibility = "private" });
        var (withdrawn, _, _) = await first.AsKarimAsync(HttpMethod.Delete, Administration);
        var (after, noLonger) = await AsAgentAsync(second, HttpMethod.Delete, CheckoutRoles + Lina);

        Assert.Equal((HttpStatusCode.Forbidden, "AgentMayNotAdminister"), (before, Proposals.Refusal(nothing)));
        Assert.Equal((HttpStatusCode.NoContent, HttpStatusCode.OK), (given, decided));
        Assert.Contains("lina@acme.example", roles.GetRawText(), StringComparison.Ordinal);
        Assert.Equal((HttpStatusCode.Forbidden, "NotATeamSpaceMember"), (elsewhere, Proposals.Refusal(notItsSpace)));
        Assert.Equal((HttpStatusCode.Forbidden, "ApiManagementMissing"), (api, Proposals.Refusal(notTheApi)));
        Assert.Equal((HttpStatusCode.NoContent, HttpStatusCode.Forbidden, "AgentMayNotAdminister"), (withdrawn, after, Proposals.Refusal(noLonger)));
    }

    // The name of an agent is no secret: another program of the same person writes the header by itself.
    [Fact]
    public async Task Another_program_does_not_take_what_an_agent_administers()
    {
        var host = await StartedAsync("file");
        await ConnectAsync(host, new { client = "claude-code", space = "checkout", administration = new { charge = "roles", days = 7 } });

        var (status, refusal, _) = await host.AsKarimAsync(HttpMethod.Put, CheckoutRoles, LinaReads, "paiements", (Agent, AgentReference.Of(Claude).Text), (TestIdentity.ClientHeader, "a-script"));

        Assert.Equal((HttpStatusCode.Forbidden, "AgentMayNotAdminister"), (status, Proposals.Refusal(refusal)));
    }

    // AC-05: the lock holds whatever the agent was given; its own rights and the reviews are its person's too.
    [Theory]
    [InlineData("GET", "/api/my-tokens")]
    [InlineData("POST", "/api/my-tokens")]
    [InlineData("DELETE", "/api/personal-tokens/one")]
    [InlineData("GET", "/api/admin/personal-tokens")]
    [InlineData("GET", "/api/admin/team-spaces/checkout/personal-tokens")]
    [InlineData("PATCH", "/api/admin/personal-token-policy")]
    [InlineData("PUT", "own")]
    [InlineData("DELETE", "own")]
    [InlineData("PUT", "/api/admin/team-spaces/checkout/api-rights")]
    [InlineData("GET", "/api/admin/join-requests")]
    [InlineData("PUT", "/api/portal/apis/cart-api/recette")]
    [InlineData("PUT", "/api/portal/apis/cart-api/partners/lumen-bank")]
    [InlineData("POST", "/api/proposals/p-1/approval")]
    public async Task What_no_agent_does_is_refused_to_one_that_administers(string method, string route)
    {
        var host = await StartedAsync("file");
        await ConnectAsync(host, new { client = "claude-code", space = "checkout", mayPropose = true, administration = new { charge = "roles", days = 30 } });

        var (status, refusal) = await AsAgentAsync(host, new HttpMethod(method), route == "own" ? Administration : route, method == "GET" ? null : new { });

        Assert.Equal((HttpStatusCode.Forbidden, "AgentNotAccepted"), (status, Proposals.Refusal(refusal)));
    }

    [Theory]
    [InlineData("""{"charge":"api","api":"cart-api","days":31}""", HttpStatusCode.UnprocessableEntity, "AgentAdministrationTooLong")]
    [InlineData("""{"charge":"roles","days":0}""", HttpStatusCode.UnprocessableEntity, "AgentAdministrationTooLong")]
    [InlineData("""{"charge":"api","api":"payments-api"}""", HttpStatusCode.NotFound, "ApiNotOwnedBySpace")]
    [InlineData("""{"charge":"api"}""", HttpStatusCode.BadRequest, "MalformedRequest")]
    [InlineData("""{"charge":"api","api":""}""", HttpStatusCode.BadRequest, "MalformedRequest")]
    [InlineData("""{"charge":"roles","api":"cart-api"}""", HttpStatusCode.BadRequest, "MalformedRequest")]
    [InlineData("""{"charge":"instance"}""", HttpStatusCode.BadRequest, "MalformedRequest")]
    [InlineData("{}", HttpStatusCode.BadRequest, "MalformedRequest")]
    [InlineData("null", HttpStatusCode.BadRequest, "MalformedRequest")]
    public async Task What_cannot_be_given_gives_nothing_then_nor_at_the_connection(string body, HttpStatusCode expected, string reason)
    {
        var host = await StartedAsync("file");
        var asked = JsonDocument.Parse(body).RootElement;
        await PresentAsync(host);

        if (body != "null")
        {
            var (connecting, refused, _) = await host.AsKarimAsync(HttpMethod.Post, "/api/my-agents/connections", new { client = "claude-code", space = "checkout", administration = asked });
            Assert.Equal((expected, reason), (connecting, Proposals.Refusal(refused)));
        }

        await host.AsKarimAsync(HttpMethod.Post, "/api/my-agents/connections", new { client = "claude-code", space = "checkout" });
        var (status, refusal, _) = await host.AsKarimAsync(HttpMethod.Put, Administration, asked);
        var (_, mine, _) = await host.AsKarimAsync(HttpMethod.Get, "/api/my-agents");

        Assert.Equal((expected, reason), (status, Proposals.Refusal(refusal)));
        Assert.Equal(JsonValueKind.Null, mine.GetProperty("agents")[0].GetProperty("rights").GetProperty("administration").ValueKind);
    }

    [Fact]
    public async Task The_page_offers_what_the_person_manages()
    {
        var host = await StartedAsync("file");

        var (_, page, _) = await host.AsKarimAsync(HttpMethod.Get, "/api/my-agents/waiting");

        Assert.Equal("""{"id":"checkout","mayPropose":true,"managesRoles":true,"managedApis":["cart-api"]}""", page.GetProperty("spaces")[0].GetRawText());
    }

    private static Task PresentAsync(PersonalTokenHost host) => new AgentJournal(host.Services.GetRequiredService<IAgentLines>())
        .RecordAsync(new RoleDecisionId(Guid.NewGuid()), agents => agents.Present(Claude, host.Services.GetRequiredService<TimeProvider>().GetUtcNow()), TestContext.Current.CancellationToken);

    private static async Task ConnectAsync(PersonalTokenHost host, object given)
    {
        await PresentAsync(host);
        var (connected, _, _) = await host.AsKarimAsync(HttpMethod.Post, "/api/my-agents/connections", given);
        Assert.Equal(HttpStatusCode.NoContent, connected);
    }

    private static async Task<(HttpStatusCode Status, JsonElement Body)> AsAgentAsync(PersonalTokenHost host, HttpMethod method, string route, object? body = null)
    {
        var (status, answer, _) = await host.AsKarimAsync(method, route, body, "paiements", (Agent, AgentReference.Of(Claude).Text), (TestIdentity.ClientHeader, PersonalTokenHost.Gateway));
        return (status, answer);
    }

    private async Task<PersonalTokenHost> StartedAsync(string mode)
    {
        var host = new PersonalTokenHost(PersonalTokenHost.StorageIn(folder.FullName, mode), clock);
        replicas.Add(host);
        await host.GiveAsync(SpaceRole.Administrator);
        await host.GiveAsync(SpaceRole.Administrator, "paiements");
        await host.HoldCatalogueAsync();
        return host;
    }
}
