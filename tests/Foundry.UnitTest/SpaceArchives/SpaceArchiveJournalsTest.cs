using Foundry.Application.Shared;
using Foundry.Application.TeamSpace;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Access;
using Foundry.Infrastructure.Stores;
using Foundry.Infrastructure.TeamContext;
using Foundry.UnitTest.ProposalAdapters;

namespace Foundry.UnitTest.SpaceArchives;

/// <summary>
/// The journal of the archiving of the team spaces (A2.2), in the file the replicas share and in the SQLite database of the state: of two
/// decisions made at once on two replicas one counts, an API is never assigned to a space archived meanwhile, a request sent twice is recorded
/// once, and a line nobody can read opens and decides nothing.
/// </summary>
public sealed class SpaceArchiveJournalsTest : IDisposable
{
    private const int Rounds = 20;
    private const string Id = "5b0f0f0e-9d55-4b52-8a0e-3a5c2b0a7f11";
    private const string Line = $$"""{"id":"{{Id}}","step":"archived","space":"livraison","person":"Nadia","at":"2027-01-20T09:00:00Z"}""";

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-archive-journal-").FullName;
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
    public async Task Of_two_archivings_or_two_restorations_at_once_one_counts(string mode)
    {
        var (first, second) = (Replica(mode), Replica(mode));
        for (var round = 0; round < Rounds; round++)
        {
            var space = new TeamSpaceId($"space-{round}");

            var archivings = await Task.WhenAll(AtOnce(() => ArchiveAsync(first, space)), AtOnce(() => ArchiveAsync(second, space)));
            Assert.Single(archivings, refusal => refusal is null);
            Assert.Single(archivings, refusal => refusal is SpaceAlreadyArchivedException);
            Assert.Equal([space], (await second.ReadAsync(Stop)).Now().Spaces);

            var restorations = await Task.WhenAll(AtOnce(() => RestoreAsync(first, space)), AtOnce(() => RestoreAsync(second, space)));
            Assert.Single(restorations, refusal => refusal is null);
            Assert.Single(restorations, refusal => refusal is SpaceNotArchivedException);
            Assert.Empty((await first.ReadAsync(Stop)).Now().Spaces);
        }

        Assert.Equal(2 * Rounds, (await first.ReadAsync(Stop)).Journal().Count);
    }

    // The two hold the journal of the assignments: whichever comes second reads what the first one decided.
    [Theory]
    [MemberData(nameof(Modes))]
    public async Task An_API_assigned_while_its_space_is_archived_either_stops_the_archiving_or_is_refused(string mode)
    {
        var (archives, assignments) = (Replica(mode), new AssignmentsToOpenSpaces(new AssignmentJournal(Assignments(mode), told.Add), Replica(mode)));
        for (var round = 0; round < Rounds; round++)
        {
            var (space, api) = (new TeamSpaceId($"space-{round}"), new ApiName($"api-{round}"));

            var refusals = await Task.WhenAll(AtOnce(() => ArchiveAsync(archives, space)), AtOnce(() => assignments.RecordAsync(new ApiAssignmentDecisionId(Guid.NewGuid()),
                (held, _) => Task.FromResult(held.Assign(new ApiAssignment(api, space), [], PartnersRead.None, new ApiAssignmentTrace("Nadia", ByNadia.At))), Stop)));

            var refused = Assert.Single(refusals, refusal => refusal is not null);
            Assert.True(refused is SpaceOwnsApisException or SpaceArchivedException, refused.ToString());
            Assert.Equal((await archives.ReadAsync(Stop)).Now().Contain(space), (await assignments.ReadAsync(Stop)).InForce().SpaceOf(api) is null);
        }

        Assert.Empty(told);
    }

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task An_archiving_sent_twice_is_recorded_once_and_not_made_again_after_a_restoration(string mode)
    {
        var journal = Replica(mode);
        var id = new RoleDecisionId(Guid.Parse(Id));

        await ArchiveAsync(journal, Delivery, id);
        await ArchiveAsync(Replica(mode), Delivery, id);
        await RestoreAsync(journal, Delivery);
        await ArchiveAsync(journal, Delivery, id);

        Assert.Empty((await journal.ReadAsync(Stop)).Now().Spaces);
        Assert.Equal(2, (await journal.ReadAsync(Stop)).Journal().Count);
    }

    [Fact]
    public async Task An_archiving_cut_short_by_a_crash_archives_nothing_and_is_made_again()
    {
        var journal = Replica("file");
        await ArchiveAsync(journal, new TeamSpaceId("retours"));
        await File.AppendAllTextAsync(Kept, """{"id":"1","step":"arch""", Stop);

        Assert.Equal([new TeamSpaceId("retours")], (await journal.ReadAsync(Stop)).Now().Spaces);
        await ArchiveAsync(journal, Delivery);

        Assert.Equal([Delivery, new TeamSpaceId("retours")], (await journal.ReadAsync(Stop)).Now().Spaces);
    }

    [Theory]
    [InlineData("{ torn")]
    [InlineData("null")]
    [InlineData("""{"step":"archived","space":"livraison","person":"Nadia","at":"2027-01-20T09:00:00Z"}""")]
    [InlineData("""{"id":"1","step":"frozen","space":"livraison","person":"Nadia","at":"2027-01-20T09:00:00Z"}""")]
    [InlineData("""{"id":"1","space":"livraison","person":"Nadia","at":"2027-01-20T09:00:00Z"}""")]
    [InlineData("""{"id":"1","step":"archived","person":"Nadia","at":"2027-01-20T09:00:00Z"}""")]
    [InlineData("""{"id":"1","step":"archived","space":"Not A Space","person":"Nadia","at":"2027-01-20T09:00:00Z"}""")]
    [InlineData("""{"id":"1","step":"archived","space":"livraison","at":"2027-01-20T09:00:00Z"}""")]
    [InlineData("""{"id":"1","step":"archived","space":"livraison","person":"Nadia"}""")]
    [InlineData("""{"id":"1","step":"archived","space":"livraison","person":"Nadia","at":"yesterday"}""")]
    public async Task A_line_nobody_can_read_opens_and_decides_nothing_and_the_operator_is_told_once(string damage)
    {
        var journal = Replica("file");
        await ArchiveAsync(journal, new TeamSpaceId("retours"));
        await File.AppendAllTextAsync(Kept, damage + "\n", Stop);
        var kept = await File.ReadAllTextAsync(Kept, Stop);

        await Assert.ThrowsAsync<ArchivedSpacesUnreadableException>(() => ((IArchivedSpaces)journal).ReadAsync(Stop));
        await Assert.ThrowsAsync<ArchivedSpacesUnreadableException>(() => ArchiveAsync(journal, new TeamSpaceId("stock")));
        await Assert.ThrowsAsync<ArchivedSpacesUnreadableException>(() => RestoreAsync(journal, new TeamSpaceId("retours")));

        Assert.Equal(kept, await File.ReadAllTextAsync(Kept, Stop));
        Assert.StartsWith("No team space is opened, archived or restored", Assert.Single(told), StringComparison.Ordinal);
    }

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task A_journal_of_the_assignments_nobody_can_read_stops_the_archivings_alone_and_is_the_one_named(string mode)
    {
        var journal = Replica(mode);
        await ArchiveAsync(journal, Delivery);
        await Assignments(mode).AppendAsync("7", (_, _) => Task.FromResult<string?>("{\"id\":\"7\"}"), Stop);

        await Assert.ThrowsAsync<ApiAssignmentsUnreadableException>(() => ArchiveAsync(journal, new TeamSpaceId("stock")));
        await RestoreAsync(journal, Delivery);

        Assert.Empty((await journal.ReadAsync(Stop)).Now().Spaces);
        Assert.StartsWith("No team space is archived while the journal of the assignments of the APIs cannot be read", Assert.Single(told), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_file_of_the_assignments_nobody_can_open_stops_the_archivings_alone_and_is_the_one_named()
    {
        var journal = Replica("file");
        await ArchiveAsync(journal, Delivery);
        File.Delete(Path.Combine(folder, ".access", "api-assignments.jsonl"));
        File.CreateSymbolicLink(Path.Combine(folder, ".access", "api-assignments.jsonl"), Kept);

        await Assert.ThrowsAsync<ApiAssignmentsUnreadableException>(() => ArchiveAsync(journal, new TeamSpaceId("stock")));
        await RestoreAsync(journal, Delivery);

        Assert.Empty((await journal.ReadAsync(Stop)).Now().Spaces);
    }

    // FR-607: a name nobody can tell is withheld from the partners by withholding every text.
    [Fact]
    public async Task The_names_given_to_the_spaces_are_unknown_while_nobody_can_tell_which_are_archived()
    {
        var journal = Replica("file");
        await ArchiveAsync(journal, Delivery);
        var names = new GivenSpaceNames(new SpacesNotArchived(new FileSpaceJournal(folder), journal), told.Add);
        Assert.Equal([], await names.EverGivenAsync(Stop));

        await File.AppendAllTextAsync(Kept, "{ torn\n", Stop);

        Assert.Null(await names.EverGivenAsync(Stop));
        Assert.Contains(told, line => line.Contains("the journal of the team spaces cannot be read", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_decision_reads_back_as_recorded_and_the_operator_is_told_again_once_the_journal_was_repaired()
    {
        var journal = Replica("file");
        await ArchiveAsync(journal, Delivery, new RoleDecisionId(Guid.Parse(Id)));
        Assert.Equal(Line + "\n", await File.ReadAllTextAsync(Kept, Stop));

        for (var time = 1; time <= 2; time++)
        {
            await File.AppendAllTextAsync(Kept, "{ torn\n", Stop);
            await Assert.ThrowsAsync<ArchivedSpacesUnreadableException>(() => journal.ReadAsync(Stop));
            Assert.Equal(time, told.Count);
            await File.WriteAllTextAsync(Kept, Line + "\n", Stop);
            Assert.Equal([Delivery], (await journal.ReadAsync(Stop)).Now().Spaces);
        }
    }

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    private static TeamSpaceId Delivery => new("livraison");

    private static RoleTrace ByNadia => new("Nadia", new DateTimeOffset(2027, 1, 20, 9, 0, 0, TimeSpan.Zero));

    private string Kept => Path.Combine(folder, ".access", "space-archives.jsonl");

    private static Task ArchiveAsync(SpaceArchiveJournal journal, TeamSpaceId space, RoleDecisionId? id = null) => journal.ArchiveAsync(id ?? new RoleDecisionId(Guid.NewGuid()),
        (held, assigned) => held.Archive(space, new ApisToTransfer(assigned.Names().Where(api => assigned.SpaceOf(api) == space), 0), ByNadia), Stop);

    private static Task RestoreAsync(SpaceArchiveJournal journal, TeamSpaceId space) =>
        journal.RestoreAsync(new RoleDecisionId(Guid.NewGuid()), held => held.Restore(space, ByNadia), Stop);

    private static Task<Exception?> AtOnce(Func<Task> decision) => Task.Run(async () => await Record.ExceptionAsync(decision), Stop);

    /// <summary>The journal as one replica opens it.</summary>
    private SpaceArchiveJournal Replica(string mode) =>
        new(mode == "file" ? new FileSpaceArchiveLines(folder, new FileAssignmentLines(folder)) : new DatabaseSpaceArchiveLines(State()), told.Add);

    private IAssignmentLines Assignments(string mode) => mode == "file" ? new FileAssignmentLines(folder) : new DatabaseAssignmentLines(State());

    private SqliteStateDatabase State() => new(database ??= SqliteSchema.AppliedIn(folder));
}
