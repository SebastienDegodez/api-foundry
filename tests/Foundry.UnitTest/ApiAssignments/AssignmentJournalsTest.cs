using Foundry.Application.TeamSpace;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Access;
using Foundry.Infrastructure.Stores;
using Foundry.Infrastructure.TeamContext;
using Foundry.UnitTest.ProposalAdapters;
using Foundry.UnitTest.TeamContext;

namespace Foundry.UnitTest.ApiAssignments;

/// <summary>
/// The journal of the assignments of the APIs (A4.1), in files and in SQLite: each decision reads back as recorded on every replica,
/// one identifier is kept once, of two decisions made at once the second sees the first, and a journal that cannot be read answers nobody.
/// </summary>
public sealed class AssignmentJournalsTest : IDisposable
{
    private static readonly TeamSpaceId Paiements = new("paiements");
    private static readonly ApiAssignment Facture = new(new ApiName("API Facture / v2"), Paiements);

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-assignment-journal-").FullName;
    private readonly List<string> told = [];
    private string? database;

    public static TheoryData<string> Modes => ["file", "sqlite"];

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task Each_decision_reads_back_as_recorded_on_every_replica_and_one_identifier_is_kept_once(string mode)
    {
        var (first, second) = (JournalOf(mode), JournalOf(mode));
        var id = NewId();

        var recorded = await AssignAsync(first, id, Paiements, 25);
        var again = await AssignAsync(second, id, Paiements, 25);
        Assert.Equal(Paiements, (await second.ReadAsync(Token)).InForce().SpaceOf(Facture.Api));
        await second.RecordAsync(NewId(), (held, _) => Task.FromResult(held.Withdraw(Facture.Api, new PartnersOnceWithdrawn([], LoseIt: false), PartnersRead.None, Trace(26))), Token);

        Assert.Equal((Decision(ApiAssignmentStep.Assignment, 25), null), (recorded, again));
        var kept = await first.ReadAsync(Token);
        Assert.Null(kept.InForce().SpaceOf(Facture.Api));
        Assert.Equal([Decision(ApiAssignmentStep.Withdrawal, 26), Decision(ApiAssignmentStep.Assignment, 25)], kept.Journal());
        Assert.Equal([Paiements], kept.SpacesEverAssigned());
    }

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task Of_administrators_who_assign_an_API_to_the_same_space_at_once_one_does(string mode)
    {
        var journals = Enumerable.Range(0, 8).Select(_ => JournalOf(mode)).ToList();

        var refusals = await Task.WhenAll(journals.Select(journal => Task.Run(async () => await Record.ExceptionAsync(() => AssignAsync(journal, NewId(), Paiements, 25)), Token)));

        Assert.Single(refusals, refusal => refusal is null);
        Assert.All(refusals.OfType<Exception>(), refusal => Assert.IsType<ApiAlreadyAssignedException>(refusal));
        Assert.Single((await journals[0].ReadAsync(Token)).Journal());
    }

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task What_a_decision_reads_and_cannot_is_told_as_it_is_and_records_nothing(string mode)
    {
        var journal = JournalOf(mode);

        var failure = await Record.ExceptionAsync(() => journal.RecordAsync(NewId(), (_, _) => throw new IOException("partners"), Token));

        Assert.Equal("partners", Assert.IsType<IOException>(failure).Message);
        Assert.Empty(told);
        Assert.Empty((await journal.ReadAsync(Token)).Journal());
    }

    [Fact]
    public async Task A_decision_made_but_not_written_answers_that_the_journal_does_not_open()
    {
        var journal = new AssignmentJournal(new UnwrittenLines(), told.Add);

        await Assert.ThrowsAsync<ApiAssignmentsUnreadableException>(() => AssignAsync(journal, NewId(), Paiements, 25));

        Assert.Contains("disk full", Assert.Single(told), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("{ torn")]
    [InlineData("null")]
    [InlineData("""{"id":"1","step":"claimed","api":"api-facture","space":"paiements","person":"Nadia","at":"2026-12-25T09:00:00Z"}""")]
    [InlineData("""{"id":"1","api":"api-facture","space":"paiements","person":"Nadia","at":"2026-12-25T09:00:00Z"}""")]
    [InlineData("""{"id":"1","step":"assigned","api":"api-facture","space":"Not A Space","person":"Nadia","at":"2026-12-25T09:00:00Z"}""")]
    [InlineData("""{"id":"1","step":"assigned","api":"api-facture","person":"Nadia","at":"2026-12-25T09:00:00Z"}""")]
    [InlineData("""{"id":"1","step":"assigned","space":"paiements","person":"Nadia","at":"2026-12-25T09:00:00Z"}""")]
    [InlineData("""{"id":"1","step":"assigned","api":"api-facture","space":"paiements","person":"Nadia","at":"yesterday"}""")]
    [InlineData("""{"id":"1","step":"assigned","api":"api-facture","space":"paiements","person":"Nadia"}""")]
    [InlineData("""{"id":"1","step":"assigned","api":"api-facture","space":"paiements","at":"2026-12-25T09:00:00Z"}""")]
    [InlineData("""{"step":"assigned","api":"api-facture","space":"paiements","person":"Nadia","at":"2026-12-25T09:00:00Z"}""")]
    public async Task A_line_it_cannot_read_answers_nobody_until_it_is_repaired_and_the_operator_is_told_once(string line)
    {
        await WriteAsync(line);
        var journal = JournalOf("file");

        await Assert.ThrowsAsync<ApiAssignmentsUnreadableException>(() => journal.ReadAsync(Token));
        await Assert.ThrowsAsync<ApiAssignmentsUnreadableException>(() => AssignAsync(journal, NewId(), Paiements, 25));
        Assert.Equal(line + "\n", await File.ReadAllTextAsync(Journal, Token));
        Assert.StartsWith("No API is changed or shown to belong to a team space", Assert.Single(told), StringComparison.Ordinal);

        File.Delete(Journal);
        await journal.ReadAsync(Token);
        await WriteAsync(line);
        await Assert.ThrowsAsync<ApiAssignmentsUnreadableException>(() => journal.ReadAsync(Token));
        Assert.Equal(2, told.Count);
    }

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task Who_owns_what_is_told_with_the_assignments_kept_in_the_same_place(string mode)
    {
        await AssignAsync(JournalOf(mode), NewId(), Paiements, 25);

        var owners = await RepositoriesOf(mode).OwnersAsync(Token);

        Assert.Equal(Paiements, owners.Assigned.SpaceOf(Facture.Api));
        Assert.Equal([new TeamSpaceId("checkout"), Paiements], owners.TeamSpaces);
    }

    [Fact]
    public async Task While_the_assignments_cannot_be_read_nobody_is_told_who_owns_a_repository_but_each_space_still_reads_its_own()
    {
        await WriteAsync("{ torn");
        var repositories = RepositoriesOf("file");

        await Assert.ThrowsAsync<ApiAssignmentsUnreadableException>(async () => await repositories.OwnersAsync(Token));

        Assert.Single((await repositories.RepositoriesOfAsync(new TeamSpaceId("checkout"), Token)).Scopes());
    }

    [Fact]
    public async Task A_space_an_API_is_assigned_to_exists_and_an_unreadable_journal_is_left_out_of_the_list_alone()
    {
        await AssignAsync(JournalOf("file"), NewId(), Paiements, 25);
        List<string> unread = [];
        var existing = new ExistingSpaces(new FileRoleJournal(folder), new FileApiRightJournal(folder),
            new DeclaredTeamSpaces(RepositoriesOf("file"), new FileSystemTeamSpaceFolders(folder)),
            new FileStateSpaces(folder), "foundry-admins", unread.Add);

        Assert.Equal([new TeamSpaceId("checkout"), Paiements], await existing.ReadAsync(Token));
        await WriteAsync("{ torn");

        Assert.Empty(await existing.ReadableAsync(Token));
        Assert.Equal(["a decision on the assignment of an API cannot be read"], unread);
        await Assert.ThrowsAsync<ApiAssignmentsUnreadableException>(() => existing.ReadAsync(Token));
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        Directory.Delete(folder, recursive: true);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private string Journal => Path.Combine(folder, ".access", "api-assignments.jsonl");

    private static ApiAssignmentDecisionId NewId() => new(Guid.NewGuid());

    private static ApiAssignmentTrace Trace(int day) => new("Nadia", new DateTimeOffset(2026, 12, day, 9, 0, 0, TimeSpan.Zero));

    private static ApiAssignmentDecision Decision(ApiAssignmentStep step, int day) => new(new ApiAssignmentChange(step, Facture), Trace(day));

    private static Task<ApiAssignmentDecision?> AssignAsync(AssignmentJournal journal, ApiAssignmentDecisionId id, TeamSpaceId space, int day) =>
        journal.RecordAsync(id, (held, _) => Task.FromResult(held.Assign(Facture with { Space = space }, [], PartnersRead.None, Trace(day))), Token);

    private async Task WriteAsync(string line)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Journal)!);
        await File.WriteAllTextAsync(Journal, line + "\n", Token);
    }

    /// <summary>An empty journal whose disk is full: it is read, the decision is made, its line is not written.</summary>
    private sealed class UnwrittenLines : IAssignmentLines
    {
        public Task<IReadOnlyList<string>> ReadAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<string>>([]);

        public async Task AppendAsync(string id, Func<IReadOnlyList<string>, CancellationToken, Task<string?>> next, CancellationToken cancellationToken)
        {
            Assert.NotNull(await next([], cancellationToken));
            throw new IOException("disk full");
        }
    }

    private AssignmentJournal JournalOf(string mode) => RepositoriesOf(mode).Assignments;

    /// <summary>What the spaces hold in this storage, the settings binding one repository to checkout.</summary>
    private RepositoryJournal RepositoriesOf(string mode) => new(
        mode == "file" ? new FileRepositoryLines(folder) : new DatabaseRepositoryLines(new SqliteStateDatabase(database ??= SqliteSchema.AppliedIn(folder))),
        ConfiguredTeamBindings.Of("checkout=acme/checkout-api", null), told.Add);
}
