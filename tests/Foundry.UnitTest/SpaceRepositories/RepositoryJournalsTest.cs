using Foundry.UnitTest.ApiAssignments;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Access;
using Foundry.Infrastructure.Stores;
using Foundry.Infrastructure.TeamContext;
using Foundry.UnitTest.ProposalAdapters;

namespace Foundry.UnitTest.SpaceRepositories;

/// <summary>
/// The journal of the repositories of the team spaces (A2.8), in files and in SQLite: each decision reads back as recorded beside
/// what the settings bind, one identifier is kept once, a confirmation is asked again of whoever comes second, and a journal that
/// cannot be read answers nobody.
/// </summary>
public sealed class RepositoryJournalsTest : IDisposable
{
    private static readonly TeamSpaceId Paiements = new("paiements");
    private static readonly SpaceRepository OrderApi = new(Paiements, new RepositoryName(Forge.AzureDevOps, "Contoso/Payments/order-api"));

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-repository-journal-").FullName;
    private readonly List<string> told = [];
    private string? database;

    public static TheoryData<string> Modes => ["file", "sqlite"];

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task Each_decision_reads_back_as_recorded_on_every_replica_and_one_identifier_is_kept_once(string mode)
    {
        var (first, second) = (JournalOf(mode), JournalOf(mode));
        var id = NewId();

        await first.RecordAsync(id, held => held.Attach(OrderApi, ConfirmedSpaces.None, Trace(25)), Token);
        await second.RecordAsync(id, held => held.Attach(OrderApi, ConfirmedSpaces.None, Trace(25)), Token);
        Assert.True((await second.RepositoriesOfAsync(Paiements, Token)).Covers(OrderApi.Repository));
        await second.RecordAsync(NewId(), held => held.Detach(OrderApi, Trace(26)), Token);

        Assert.False((await first.RepositoriesOfAsync(Paiements, Token)).Covers(OrderApi.Repository));
        Assert.True((await first.OwnersAsync(Token)).OwnerOf(OrderApi.Repository).IsCommon());
        Assert.Equal(
            [Decision(RepositoryStep.Detachment, 26), Decision(RepositoryStep.Attachment, 25)],
            (await first.ReadAsync(Token)).JournalOf(Paiements));
    }

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task Of_administrators_who_attach_a_repository_to_their_own_space_at_once_one_needs_no_confirmation(string mode)
    {
        var journals = Enumerable.Range(0, 8).Select(rank => (Journal: JournalOf(mode), Space: new TeamSpaceId($"team-{rank}"))).ToList();

        var refusals = await Task.WhenAll(journals.Select(one => Task.Run(async () => await Record.ExceptionAsync(() => one.Journal.RecordAsync(
            NewId(), held => held.Attach(OrderApi with { Space = one.Space }, ConfirmedSpaces.None, Trace(25)), Token)), Token)));

        Assert.Single(refusals, refusal => refusal is null);
        Assert.All(refusals.OfType<Exception>(), refusal => Assert.IsType<RepositoryAttachedElsewhereException>(refusal));
        Assert.Single((await journals[0].Journal.OwnersAsync(Token)).OwnerOf(OrderApi.Repository).Teams);
    }

    [Theory]
    [InlineData("{ torn")]
    [InlineData("null")]
    [InlineData("""{"id":"1","step":"moved","space":"paiements","forge":"github","repository":"acme/ledger","person":"Nadia","at":"2026-12-25T09:00:00Z"}""")]
    [InlineData("""{"id":"1","step":"attached","space":"Not A Space","forge":"github","repository":"acme/ledger","person":"Nadia","at":"2026-12-25T09:00:00Z"}""")]
    [InlineData("""{"id":"1","step":"attached","space":"paiements","forge":"gitlab","repository":"acme/ledger","person":"Nadia","at":"2026-12-25T09:00:00Z"}""")]
    [InlineData("""{"id":"1","step":"attached","space":"paiements","forge":"github","person":"Nadia","at":"2026-12-25T09:00:00Z"}""")]
    [InlineData("""{"id":"1","step":"attached","space":"paiements","forge":"github","repository":"acme/ledger","person":"Nadia","at":"yesterday"}""")]
    [InlineData("""{"id":"1","step":"attached","space":"paiements","forge":"github","repository":"acme/ledger","at":"2026-12-25T09:00:00Z"}""")]
    [InlineData("""{"step":"attached","space":"paiements","forge":"github","repository":"acme/ledger","person":"Nadia","at":"2026-12-25T09:00:00Z"}""")]
    public async Task A_line_it_cannot_read_answers_nobody_until_it_is_repaired_and_the_operator_is_told_once(string line)
    {
        await WriteAsync(line);
        var journal = JournalOf("file", "paiements=acme/*");

        await Assert.ThrowsAsync<TeamRepositoriesUnreadableException>(async () => await journal.RepositoriesOfAsync(Paiements, Token));
        await Assert.ThrowsAsync<TeamRepositoriesUnreadableException>(async () => await journal.OwnersAsync(Token));
        await Assert.ThrowsAsync<TeamRepositoriesUnreadableException>(() => journal.RecordAsync(NewId(), held => held.Attach(OrderApi, ConfirmedSpaces.None, Trace(25)), Token));
        Assert.Equal(line + "\n", await File.ReadAllTextAsync(Journal, Token));
        Assert.StartsWith("No repository is read for a team space", Assert.Single(told), StringComparison.Ordinal);

        await WriteAsync("");
        Assert.True((await journal.RepositoriesOfAsync(Paiements, Token)).Covers(new RepositoryName(Forge.GitHub, "acme/ledger")));
    }

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task A_store_that_does_not_open_refuses_a_decision_as_it_refuses_a_reading(string mode)
    {
        var journal = JournalOf(mode);
        Directory.CreateDirectory(Journal);
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        File.Delete(database ?? Path.Combine(folder, "none"));

        await Assert.ThrowsAsync<TeamRepositoriesUnreadableException>(() => journal.RecordAsync(NewId(), held => held.Detach(OrderApi, Trace(26)), Token));
        Assert.StartsWith("No repository is read for a team space", Assert.Single(told), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_list_of_the_team_spaces_leaves_an_unreadable_journal_out_and_a_new_space_waits_for_it()
    {
        await WriteAsync("{ torn");
        List<string> unread = [];
        var existing = new ExistingSpaces(new FileRoleJournal(folder), new FileApiRightJournal(folder),
            new Application.TeamSpace.DeclaredTeamSpaces(JournalOf("file"), new FileSystemTeamSpaceFolders(folder), Assigned.Nothing), new FileStateSpaces(folder), "foundry-admins", unread.Add);

        Assert.Empty(await existing.ReadableAsync(Token));
        Assert.Equal(["a decision on a repository of a team space cannot be read"], unread);
        await Assert.ThrowsAsync<TeamRepositoriesUnreadableException>(() => existing.ReadAsync(Token));
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        Directory.Delete(folder, recursive: true);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private string Journal => Path.Combine(folder, ".access", "repositories.jsonl");

    private static RepositoryDecisionId NewId() => new(Guid.NewGuid());

    private static RepositoryTrace Trace(int day) => new("Nadia", new DateTimeOffset(2026, 12, day, 9, 0, 0, TimeSpan.Zero));

    private static RepositoryDecision Decision(RepositoryStep step, int day) => new(new RepositoryChange(step, OrderApi), Trace(day));

    private async Task WriteAsync(string line)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Journal)!);
        await File.WriteAllTextAsync(Journal, line + "\n", Token);
    }

    private RepositoryJournal JournalOf(string mode, string? settings = null) => new(
        mode == "file" ? new FileRepositoryLines(folder) : new DatabaseRepositoryLines(new SqliteStateDatabase(database ??= SqliteSchema.AppliedIn(folder))),
        ConfiguredTeamBindings.Of(settings, null), told.Add);
}
