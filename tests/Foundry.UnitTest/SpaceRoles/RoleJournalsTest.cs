using Foundry.Application.Access;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Access;
using Foundry.Infrastructure.Stores;
using Foundry.UnitTest.ProposalAdapters;

namespace Foundry.UnitTest.SpaceRoles;

/// <summary>
/// The journal of the roles of the team spaces (A2.2), in the file the replicas share and in the SQLite database of the
/// instance's state: each decision reads back as recorded, one identifier is kept once, and another team space reads nothing of
/// it. A line that cannot be read stops the reading: skipped, the withdrawal of a role would give the role back.
/// </summary>
public sealed class RoleJournalsTest : IDisposable
{
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly GroupName Auditors = GroupName.Named("acme/auditors")!;

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-role-journal-").FullName;

    public static TheoryData<string> Modes => ["file", "sqlite"];

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task Each_decision_reads_back_as_recorded_and_one_identifier_is_kept_once(string mode)
    {
        var journal = JournalOf(mode);
        var id = new RoleDecisionId(Guid.NewGuid());
        var given = Decision(null, SpaceRole.Administrator, 22);
        var withdrawn = Decision(SpaceRole.Administrator, null, 23);

        await journal.RecordAsync(Payments, id, given, Token);
        await journal.RecordAsync(Payments, new RoleDecisionId(Guid.NewGuid()), withdrawn, Token);
        await journal.RecordAsync(Payments, id, given, Token);

        Assert.Equal([withdrawn, given], (await journal.ReadAsync(Payments, Token)).Journal());
        Assert.Empty((await journal.ReadAsync(new TeamSpaceId("checkout-team"), Token)).Journal());
    }

    [Theory]
    [InlineData("{ torn")]
    [InlineData("""{"id":"1","space":"payments-team","group":"acme/auditors","to":"owner","person":"Thomas","at":"2026-12-23T09:00:00Z"}""")]
    [InlineData("""{"id":"1","space":"payments-team","group":" ","to":"reader","person":"Thomas","at":"2026-12-23T09:00:00Z"}""")]
    [InlineData("""{"id":"1","space":"payments-team","group":"acme/auditors","to":"reader","person":"Thomas","at":"yesterday"}""")]
    [InlineData("""{"id":"1","group":"acme/auditors","to":"reader","person":"Thomas","at":"2026-12-23T09:00:00Z"}""")]
    [InlineData("""{"id":"1","space":"payments-team","to":"reader","person":"Thomas","at":"2026-12-23T09:00:00Z"}""")]
    [InlineData("""{"id":"1","space":"payments-team","group":"acme/auditors","email":"karim@acme.example","to":"reader","person":"Thomas","at":"2026-12-23T09:00:00Z"}""")]
    [InlineData("""{"id":"1","space":"payments-team","email":"karim","to":"reader","person":"Thomas","at":"2026-12-23T09:00:00Z"}""")]
    public async Task A_line_it_cannot_read_stops_the_reading(string line)
    {
        Directory.CreateDirectory(Path.Combine(folder, ".access"));
        await File.WriteAllTextAsync(Path.Combine(folder, ".access", "roles.jsonl"), line + "\n", Token);

        await Assert.ThrowsAsync<InvalidDataException>(() => JournalOf("file").ReadAsync(Payments, Token));
    }

    [Fact]
    public async Task An_append_cut_short_by_a_crash_is_not_read_and_the_next_one_takes_its_place()
    {
        var journal = JournalOf("file");
        var (given, withdrawn) = (Decision(null, SpaceRole.Reader, 22), Decision(SpaceRole.Reader, null, 23));
        await journal.RecordAsync(Payments, new RoleDecisionId(Guid.NewGuid()), given, Token);
        await File.AppendAllTextAsync(Path.Combine(folder, ".access", "roles.jsonl"), """{"id":"1","space":"paym""", Token);
        Assert.Equal([given], (await journal.ReadAsync(Payments, Token)).Journal());

        await journal.RecordAsync(Payments, new RoleDecisionId(Guid.NewGuid()), withdrawn, Token);

        Assert.Equal([withdrawn, given], (await journal.ReadAsync(Payments, Token)).Journal());
    }

    [Fact]
    public async Task A_whole_last_line_without_its_end_of_line_is_kept_by_the_next_append()
    {
        var journal = JournalOf("file");
        var (given, withdrawn) = (Decision(null, SpaceRole.Reader, 22), Decision(SpaceRole.Reader, null, 23));
        await journal.RecordAsync(Payments, new RoleDecisionId(Guid.NewGuid()), given, Token);
        var file = Path.Combine(folder, ".access", "roles.jsonl");
        await File.WriteAllTextAsync(file, (await File.ReadAllTextAsync(file, Token)).TrimEnd('\n'), Token);

        await journal.RecordAsync(Payments, new RoleDecisionId(Guid.NewGuid()), withdrawn, Token);

        Assert.Equal([withdrawn, given], (await journal.ReadAsync(Payments, Token)).Journal());
    }

    [Theory]
    [InlineData(" Karim@ACME.example ", "karim@acme.example")]
    [InlineData("karim", null)]
    [InlineData("@acme.example", null)]
    [InlineData("karim@", null)]
    [InlineData("karim@acme@example", null)]
    [InlineData("karim leroy@acme.example", null)]
    [InlineData("karim\u0007@acme.example", null)]
    [InlineData(null, null)]
    public void A_person_is_named_by_an_address_whatever_its_case(string? text, string? named) => Assert.Equal(named, PersonEmail.Named(text)?.Value);

    [Theory]
    [InlineData("  acme/payments ", "acme/payments")]
    [InlineData(" ", null)]
    [InlineData(null, null)]
    [InlineData("acme\npayments", null)]
    public void A_group_is_named_as_the_identity_provider_does(string? text, string? expected) => Assert.Equal(expected, GroupName.Named(text)?.Value);

    [Fact]
    public void A_group_has_at_most_256_characters()
    {
        Assert.NotNull(GroupName.Named(new string('g', 256)));
        Assert.Null(GroupName.Named(new string('g', 257)));
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        Directory.Delete(folder, recursive: true);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private IRoleJournalGateway JournalOf(string mode) => mode == "file"
        ? new FileRoleJournal(folder)
        : new DatabaseRoleJournal(new SqliteStateDatabase(SqliteSchema.AppliedIn(folder)));

    private static RoleDecision Decision(SpaceRole? from, SpaceRole? to, int day) =>
        new(new RoleChange(Auditors, new RoleReplacement(from, to)), new RoleTrace("Thomas", new DateTimeOffset(2026, 12, day, 9, 0, 0, TimeSpan.Zero)));
}
