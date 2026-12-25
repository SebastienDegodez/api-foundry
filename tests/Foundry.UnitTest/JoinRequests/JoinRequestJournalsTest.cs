using Foundry.Application.Access;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Access;
using Foundry.Infrastructure.Stores;
using Foundry.UnitTest.ProposalAdapters;

namespace Foundry.UnitTest.JoinRequests;

/// <summary>
/// The journal of the requests to join the team spaces (A2.10, A2.11), in the file the replicas share and in the SQLite database of the state: of
/// two answers given at once on two replicas one counts, a request is made once, an answer cut short leaves the request waiting, and a line
/// nobody can read lets nobody ask nor answer.
/// </summary>
public sealed class JoinRequestJournalsTest : IDisposable
{
    private const int Rounds = 20;

    private static readonly TeamSpaceId Payments = new("paiements");
    private static readonly PersonEmail Claire = PersonEmail.Named("claire@acme.example")!;

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-join-journal-").FullName;
    private readonly List<string> told = [];
    private string? database;

    public static TheoryData<string> Modes => ["file", "sqlite"];

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        Directory.Delete(folder, recursive: true);
    }

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task Of_an_acceptance_and_a_refusal_at_once_one_counts_and_the_role_agrees_with_it(string mode)
    {
        var (first, second, roles) = (JournalOf(mode), JournalOf(mode), RolesOf(mode));
        for (var round = 0; round < Rounds; round++)
        {
            var (id, person) = (new JoinRequestId(Guid.NewGuid()), PersonEmail.Named($"person-{round}@acme.example")!);
            await first.RecordAsync(requests => requests.Ask(new JoinRequest(id, new JoinWish(Payments, person)), By(person.Value)), Stop);

            var answers = await Task.WhenAll(
                Task.Run(() => AnsweredAsync(() => first.AcceptAsync(NewId(), requests => requests.Accept(id, SpaceRole.Contributor, By("Inès")), Stop)), Stop),
                Task.Run(() => AnsweredAsync(() => second.RecordAsync(requests => requests.Refuse(id, By("Nadia")), Stop)), Stop));

            var given = (await roles.ReadAsync(Payments, Stop)).StrongestOf([person]);
            Assert.Single(answers, answered => answered);
            Assert.Equal(answers[0] ? SpaceRole.Contributor : null, given);
            Assert.Equal(answers[1], (await second.ReadAsync(Stop)).ReadBy(person).Any(entry => entry.Standing is JoinStanding.Refused));
            Assert.Empty((await first.ReadAsync(Stop)).Waiting());
        }
    }

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task Of_an_acceptance_and_a_withdrawal_at_once_one_counts_and_the_role_agrees_with_it(string mode)
    {
        var (first, second, roles) = (JournalOf(mode), JournalOf(mode), RolesOf(mode));
        for (var round = 0; round < Rounds; round++)
        {
            var (id, person) = (new JoinRequestId(Guid.NewGuid()), PersonEmail.Named($"person-{round}@acme.example")!);
            await first.RecordAsync(requests => requests.Ask(new JoinRequest(id, new JoinWish(Payments, person)), By(person.Value)), Stop);

            var answers = await Task.WhenAll(
                Task.Run(() => AnsweredAsync(() => first.AcceptAsync(NewId(), requests => requests.Accept(id, SpaceRole.Contributor, By("Inès")), Stop)), Stop),
                Task.Run(() => AnsweredAsync(() => second.RecordAsync(requests => requests.Withdraw(id, person, By(person.Value)), Stop)), Stop));

            Assert.Single(answers, answered => answered);
            Assert.Equal(answers[0] ? SpaceRole.Contributor : null, (await roles.ReadAsync(Payments, Stop)).StrongestOf([person]));
        }
    }

    // Example 9, at the worst moment: the acceptance was decided from no role, and its line is not written yet.
    [Theory]
    [MemberData(nameof(Modes))]
    public async Task A_role_given_directly_while_a_request_is_accepted_is_not_replaced_by_the_one_accepted(string mode)
    {
        var (journal, roles) = (JournalOf(mode), RolesOf(mode));
        var id = await AskedAsync(journal);
        var directly = new RoleDecision(new RoleChange(Claire, new RoleReplacement(null, SpaceRole.Administrator)), By("Nadia"));
        var given = Task.CompletedTask;

        await journal.AcceptAsync(NewId(), requests =>
        {
            var accepted = requests.Accept(id, SpaceRole.Contributor, By("Inès"));
            given = Task.Run(() => roles.RecordAsync(Payments, NewId(), directly, Stop), Stop);
            SpinWait.SpinUntil(() => given.IsCompleted, TimeSpan.FromMilliseconds(300));
            return accepted;
        }, Stop);
        await given;

        Assert.Equal(SpaceRole.Administrator, (await roles.ReadAsync(Payments, Stop)).StrongestOf([Claire]));
    }

    // The use case read the roles before the journal was held.
    [Theory]
    [MemberData(nameof(Modes))]
    public async Task A_role_given_just_before_a_request_is_recorded_refuses_it(string mode)
    {
        await RolesOf(mode).RecordAsync(Payments, NewId(), new RoleDecision(new RoleChange(Claire, new RoleReplacement(null, SpaceRole.Reader)), By("Nadia")), Stop);

        await Assert.ThrowsAsync<AlreadyInTeamSpaceException>(() => AskedAsync(JournalOf(mode)));
    }

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task Of_two_acceptances_at_once_one_decision_joins_the_journal_of_the_roles(string mode)
    {
        var id = await AskedAsync(JournalOf(mode));
        var replicas = Enumerable.Range(0, 8).Select(_ => JournalOf(mode)).ToList();

        var answers = await Task.WhenAll(replicas.Select(replica => Task.Run(
            () => AnsweredAsync(() => replica.AcceptAsync(NewId(), requests => requests.Accept(id, SpaceRole.Reader, By("Inès")), Stop)), Stop)));

        Assert.Single(answers, answered => answered);
        Assert.Single((await RolesOf(mode).ReadAsync(Payments, Stop)).Journal());
    }

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task Of_the_same_request_made_at_once_one_waits(string mode)
    {
        var replicas = Enumerable.Range(0, 8).Select(_ => JournalOf(mode)).ToList();

        var refusals = await Task.WhenAll(replicas.Select(replica => Task.Run(async () => await Record.ExceptionAsync(() => AskedAsync(replica)), Stop)));

        Assert.Equal(1, refusals.Count(refusal => refusal is null));
        Assert.Equal(7, refusals.Count(refusal => refusal is JoinRequestAlreadyWaitingException));
        Assert.Single((await JournalOf(mode).ReadAsync(Stop)).Waiting());
    }

    // The only write of an acceptance is the role: cut short, nothing was given and the request still waits.
    [Fact]
    public async Task An_acceptance_cut_short_by_a_crash_leaves_the_request_waiting()
    {
        var id = await AskedAsync(JournalOf("file"));
        await File.WriteAllTextAsync(Path.Combine(folder, ".access", "roles.jsonl"), """{"id":"1","space":"paiem""", Stop);

        Assert.Single((await JournalOf("file").ReadAsync(Stop)).Waiting());
        await JournalOf("file").AcceptAsync(NewId(), requests => requests.Accept(id, SpaceRole.Contributor, By("Inès")), Stop);

        Assert.Empty((await JournalOf("file").ReadAsync(Stop)).Waiting());
    }

    [Theory]
    [InlineData("{ torn")]
    [InlineData("null")]
    [InlineData("""{"id":"not one","step":"asked","space":"paiements","email":"claire@acme.example","rolesGiven":0,"person":"Claire","at":"2027-01-12T09:00:00Z"}""")]
    [InlineData("""{"id":"5b0f0f0e-9d55-4b52-8a0e-3a5c2b0a7f11","step":"forgotten","space":"paiements","email":"claire@acme.example","rolesGiven":0,"person":"Claire","at":"2027-01-12T09:00:00Z"}""")]
    [InlineData("""{"id":"5b0f0f0e-9d55-4b52-8a0e-3a5c2b0a7f11","step":"refused","space":"Paiements !","email":"claire@acme.example","rolesGiven":0,"person":"Claire","at":"2027-01-12T09:00:00Z"}""")]
    [InlineData("""{"id":"5b0f0f0e-9d55-4b52-8a0e-3a5c2b0a7f11","step":"refused","space":"paiements","email":"claire","rolesGiven":0,"person":"Claire","at":"2027-01-12T09:00:00Z"}""")]
    [InlineData("""{"id":"5b0f0f0e-9d55-4b52-8a0e-3a5c2b0a7f11","step":"refused","space":"paiements","email":"claire@acme.example","person":"Claire","at":"2027-01-12T09:00:00Z"}""")]
    [InlineData("""{"id":"5b0f0f0e-9d55-4b52-8a0e-3a5c2b0a7f11","step":"refused","space":"paiements","email":"claire@acme.example","rolesGiven":0,"at":"2027-01-12T09:00:00Z"}""")]
    [InlineData("""{"id":"5b0f0f0e-9d55-4b52-8a0e-3a5c2b0a7f11","step":"refused","space":"paiements","email":"claire@acme.example","rolesGiven":0,"person":"Claire","at":"yesterday"}""")]
    public async Task A_line_nobody_can_read_lets_nobody_ask_nor_answer_and_the_operator_is_told_once(string damage)
    {
        var journal = JournalOf("file");
        var id = await AskedAsync(journal);
        var file = Path.Combine(folder, ".access", "join-requests.jsonl");
        await File.AppendAllTextAsync(file, damage + "\n", Stop);
        var kept = await File.ReadAllTextAsync(file, Stop);

        await Assert.ThrowsAsync<JoinRequestsUnreadableException>(() => journal.ReadAsync(Stop));
        await Assert.ThrowsAsync<JoinRequestsUnreadableException>(() => journal.AcceptAsync(NewId(), requests => requests.Accept(id, SpaceRole.Reader, By("Inès")), Stop));
        await Assert.ThrowsAsync<JoinRequestsUnreadableException>(() => journal.RecordAsync(requests => requests.Refuse(id, By("Inès")), Stop));

        Assert.Equal(kept, await File.ReadAllTextAsync(file, Stop));
        Assert.StartsWith("No request to join a team space is made nor answered while the journal", Assert.Single(told), StringComparison.Ordinal);
    }

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    private static RoleDecisionId NewId() => new(Guid.NewGuid());

    private static RoleTrace By(string person) => new(person, new DateTimeOffset(2027, 1, 12, 9, 0, 0, TimeSpan.Zero));

    private static async Task<JoinRequestId> AskedAsync(JoinRequestJournal journal)
    {
        var id = new JoinRequestId(Guid.NewGuid());
        await journal.RecordAsync(requests => requests.Ask(new JoinRequest(id, new JoinWish(Payments, Claire)), By("Claire")), Stop);
        return id;
    }

    /// <summary>Whether this answer counted; the other one is refused, and nothing else is let pass.</summary>
    private static async Task<bool> AnsweredAsync(Func<Task> answer)
    {
        try
        {
            await answer();
            return true;
        }
        catch (JoinRequestNotWaitingException)
        {
            return false;
        }
    }

    private string Database => database ??= SqliteSchema.AppliedIn(folder);

    private IRoleJournalGateway RolesOf(string mode) => mode == "file" ? new FileRoleJournal(folder) : new DatabaseRoleJournal(new SqliteStateDatabase(Database));

    /// <summary>The journal as one replica opens it.</summary>
    private JoinRequestJournal JournalOf(string mode) => new(mode == "file"
        ? new FileJoinRequestLines(folder, new FileRoleJournal(folder))
        : new DatabaseJoinRequestLines(new SqliteStateDatabase(Database)), told.Add);
}
