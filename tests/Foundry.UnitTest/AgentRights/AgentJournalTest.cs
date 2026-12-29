using Foundry.Application.Access;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Access;
using Foundry.Infrastructure.Stores;
using Foundry.UnitTest.ProposalAdapters;

namespace Foundry.UnitTest.AgentRights;

/// <summary>
/// The journal of the agents (A6.5), in the file the replicas share and in the SQLite database of the state: what several replicas write at once all
/// holds, and a line nobody can read, which may take a right away, refuses every agent.
/// </summary>
public sealed class AgentJournalTest : IDisposable
{
    private static readonly PersonId Karim = new("https://sso.acme.example", "karim");
    private static readonly DateTimeOffset At = new(2027, 1, 12, 9, 0, 0, TimeSpan.Zero);
    private static readonly TokenScope Payments = new(new TeamSpaceId("payments-team"), TokenAbility.Generation);

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-agent-journal-").FullName;
    private readonly List<string> told = [];
    private string? database;

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        Directory.Delete(folder, recursive: true);
    }

    [Theory]
    [InlineData("file")]
    [InlineData("sqlite")]
    public async Task Agents_that_ask_at_once_on_several_replicas_all_wait_each_once(string mode)
    {
        string[] clients = ["claude-code", "assistant", "claude-code", "recette", "assistant", "recette"];
        var replicas = clients.Select(client => (Journal: JournalOf(mode), Agent: AgentOf(client))).ToList();

        await Task.WhenAll(replicas.Select(replica => Task.Run(() => replica.Journal.RecordAsync(NewId(), held => held.Present(replica.Agent, At), Stop), Stop)));

        var held = await JournalOf(mode).ReadAsync(Stop);
        Assert.Equal(["assistant", "claude-code", "recette"], held.WaitingFor(Karim, At).Select(waiting => waiting.Agent.Client.Id).Order(StringComparer.Ordinal));
    }

    [Theory]
    [InlineData("file", null)]
    [InlineData("sqlite", null)]
    [InlineData("file", "roles")]
    [InlineData("sqlite", "api:api:cart, « v2 »")]
    public async Task A_connection_is_read_again_with_its_space_and_what_was_given(string mode, string? charge)
    {
        Domain.Access.AgentRights given = new(Payments, charge is null ? null : new AgentAdministration(AgentCharge.Read(charge)!, new DateOnly(2027, 1, 19)));
        var agent = AgentOf("claude-code");
        await JournalOf(mode).RecordAsync(NewId(), held => held.Present(agent, At), Stop);
        await JournalOf(mode).RecordAsync(NewId(), held => held.Answer(agent, AgentAnswer.Connection(given), new RoleTrace("Karim", At)), Stop);

        Assert.Equal(given, (await JournalOf(mode).ReadAsync(Stop)).RightsOf(agent));
    }

    [Theory]
    [InlineData("{ torn")]
    [InlineData("null")]
    [InlineData("""{"step":"asked","subject":"karim","client":"claude-code","by":"karim","at":"2027-01-12T09:00:00Z"}""")]
    [InlineData("""{"step":"asked","issuer":"https://sso.acme.example","client":"claude-code","by":"karim","at":"2027-01-12T09:00:00Z"}""")]
    [InlineData("""{"step":"asked","issuer":"https://sso.acme.example","subject":"karim","by":"karim","at":"2027-01-12T09:00:00Z"}""")]
    [InlineData("""{"step":"asked","issuer":"https://sso.acme.example","subject":"karim","client":"claude-code","by":"karim"}""")]
    [InlineData("""{"step":"asked","issuer":"https://sso.acme.example","subject":"karim","client":"claude-code","at":"2027-01-12T09:00:00Z"}""")]
    [InlineData("""{"step":"asked","issuer":"https://sso.acme.example","subject":"karim","client":"claude-code","by":"karim","at":"yesterday"}""")]
    [InlineData("""{"step":"withdrawn","issuer":"https://sso.acme.example","subject":"karim","client":"claude-code","by":"karim","at":"2027-01-12T09:00:00Z"}""")]
    [InlineData("""{"step":"connected","issuer":"https://sso.acme.example","subject":"karim","client":"claude-code","by":"karim","at":"2027-01-12T09:00:00Z","permission":"reading"}""")]
    [InlineData("""{"step":"connected","issuer":"https://sso.acme.example","subject":"karim","client":"claude-code","by":"karim","at":"2027-01-12T09:00:00Z","space":"payments-team","permission":"all"}""")]
    [InlineData("""{"step":"connected","issuer":"https://sso.acme.example","subject":"karim","client":"claude-code","by":"karim","at":"2027-01-12T09:00:00Z","space":"payments-team","permission":"reading","administers":"roles"}""")]
    [InlineData("""{"step":"connected","issuer":"https://sso.acme.example","subject":"karim","client":"claude-code","by":"karim","at":"2027-01-12T09:00:00Z","space":"payments-team","permission":"reading","until":"2027-01-19"}""")]
    [InlineData("""{"step":"connected","issuer":"https://sso.acme.example","subject":"karim","client":"claude-code","by":"karim","at":"2027-01-12T09:00:00Z","space":"payments-team","permission":"reading","administers":"api:","until":"2027-01-19"}""")]
    [InlineData("""{"step":"connected","issuer":"https://sso.acme.example","subject":"karim","client":"claude-code","by":"karim","at":"2027-01-12T09:00:00Z","space":"payments-team","permission":"reading","administers":"instance","until":"2027-01-19"}""")]
    [InlineData("""{"step":"connected","issuer":"https://sso.acme.example","subject":"karim","client":"claude-code","by":"karim","at":"2027-01-12T09:00:00Z","space":"payments-team","permission":"reading","administers":"roles","until":"always"}""")]
    public async Task A_line_nobody_can_read_refuses_every_agent_and_the_operator_is_told_once(string damage)
    {
        var journal = JournalOf("file");
        await journal.RecordAsync(NewId(), held => held.Present(AgentOf("claude-code"), At), Stop);
        var file = Path.Combine(folder, ".access", "agents.jsonl");
        var sound = await File.ReadAllTextAsync(file, Stop);
        await File.AppendAllTextAsync(file, damage + "\n", Stop);

        await Assert.ThrowsAsync<AgentConnectionsUnreadableException>(() => journal.ReadAsync(Stop));
        await Assert.ThrowsAsync<AgentConnectionsUnreadableException>(() => journal.RecordAsync(NewId(), held => held.Present(AgentOf("recette"), At), Stop));

        Assert.Equal(sound + damage + "\n", await File.ReadAllTextAsync(file, Stop));
        Assert.StartsWith("Agents are refused, and none is connected", Assert.Single(told), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("file")]
    [InlineData("sqlite")]
    public async Task A_last_activity_is_kept_once_an_hour_and_told_unknown_when_nobody_can_read_it(string mode)
    {
        PersonAgent damaged = AgentOf("claude-code"), sound = AgentOf("recette");
        AgentUses first = UsesOf(mode), second = UsesOf(mode);
        await first.KeepAsync(new AgentUse(damaged, At), Stop);
        await second.KeepAsync(new AgentUse(damaged, At.AddMinutes(59)), Stop);
        Assert.Equal(At, (await second.LastOfAsync([damaged, sound], Stop)).Single().Value);

        if (mode == "file")
        {
            await File.WriteAllTextAsync(Assert.Single(Directory.GetFiles(Path.Combine(folder, ".access", "agent-uses"))), "2027-01", Stop);
        }
        else
        {
            SqliteSchema.Execute(database!, "UPDATE agent_uses SET used_at = 'yesterday'");
        }

        await second.KeepAsync(new AgentUse(sound, At), Stop);
        var last = await first.LastOfAsync([damaged, sound], Stop);
        Assert.Equal((null, At), (last[damaged], last[sound]));
        Assert.StartsWith("The last use of an agent is shown as unknown", Assert.Single(told), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_database_that_does_not_answer_refuses_every_agent()
    {
        var journal = JournalOf("sqlite");
        SqliteSchema.Execute(database!, "DROP TABLE agent_steps");

        await Assert.ThrowsAsync<AgentConnectionsUnreadableException>(() => journal.ReadAsync(Stop));
        Assert.Single(told);
    }

    // Between the reading that checks what the person may give and the writing, the agent may have been connected again elsewhere.
    [Fact]
    public void A_right_checked_for_one_space_is_not_given_in_another()
    {
        var agent = AgentOf("claude-code");
        RoleTrace trace = new("Karim", At);
        TokenScope loyalty = new(new TeamSpaceId("loyalty"), TokenAbility.Reading);
        var held = AgentConnections.Of([new AgentEntry(agent, new AgentMoment(AgentAnswer.Connection(new Domain.Access.AgentRights(loyalty, null)), trace))]);

        Assert.Throws<AgentNotFoundException>(() => held.Change(agent, Payments, trace));
        Assert.Equal(loyalty with { Permission = TokenAbility.Generation }, held.Change(agent, loyalty with { Permission = TokenAbility.Generation }, trace)!.Moment.Answer.Rights!.Scope);
        Assert.Throws<AgentNotFoundException>(() => held.Administer(agent, Payments.Space, new AgentAdministration(AgentCharge.Roles, new DateOnly(2027, 1, 19)), trace));
    }

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    private static RoleDecisionId NewId() => new(Guid.NewGuid());

    private static PersonAgent AgentOf(string client) => new(Karim, AgentClient.Named(client)!);

    private AgentUses UsesOf(string mode) => new(new RememberedTokenUses(mode == "file"
        ? new FileTokenUses(folder, "agent-uses")
        : new DatabaseAgentUses(new SqliteStateDatabase(database ??= SqliteSchema.AppliedIn(folder))), told.Add, "an agent"));

    private AgentJournal JournalOf(string mode) => new(mode == "file"
        ? new FileAgentLines(folder)
        : new DatabaseAgentLines(new SqliteStateDatabase(database ??= SqliteSchema.AppliedIn(folder))), told.Add);
}
