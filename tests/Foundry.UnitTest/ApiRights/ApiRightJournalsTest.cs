using Foundry.Application.Access;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Access;
using Foundry.Infrastructure.Stores;
using Foundry.UnitTest.ProposalAdapters;

namespace Foundry.UnitTest.ApiRights;

/// <summary>
/// The journal of the rights on single APIs (A2.2), in the file the replicas share and in the SQLite database of the instance's
/// state: each decision reads back as recorded, one identifier is kept once, and another team space reads nothing of it. A line
/// that cannot be read stops the reading: skipped, the withdrawal of a right would give it back.
/// </summary>
public sealed class ApiRightJournalsTest : IDisposable
{
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly HeldApi KarimOnPayments = new(PersonEmail.Named("karim@acme.example")!, new ApiName("API Payments / v2"));
    private static readonly HeldApi AuditorsOnPayments = new(GroupName.Named("acme/auditors")!, new ApiName("API Payments / v2"));

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-api-right-journal-").FullName;

    public static TheoryData<string> Modes => ["file", "sqlite"];

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task Each_decision_reads_back_as_recorded_and_one_identifier_is_kept_once(string mode)
    {
        var journal = JournalOf(mode);
        var id = new RoleDecisionId(Guid.NewGuid());
        var given = Decision(KarimOnPayments, null, ApiRight.Manage, 21);
        var lowered = Decision(KarimOnPayments, ApiRight.Manage, ApiRight.Modify, 22);
        var withdrawn = Decision(AuditorsOnPayments, ApiRight.Read, null, 23);

        await journal.RecordAsync(Payments, id, given, Token);
        await journal.RecordAsync(Payments, new RoleDecisionId(Guid.NewGuid()), lowered, Token);
        await journal.RecordAsync(Payments, new RoleDecisionId(Guid.NewGuid()), withdrawn, Token);
        await journal.RecordAsync(Payments, id, given, Token);

        Assert.Equal([withdrawn, lowered, given], (await journal.ReadAsync(Payments, Token)).Journal());
        Assert.Empty((await journal.ReadAsync(new TeamSpaceId("checkout-team"), Token)).Journal());
        Assert.Equal([lowered], Assert.Single(await ((IKeptApiRightsGateway)journal).ReadAllAsync(Token)).InForce());
    }

    [Theory]
    [InlineData("{ torn")]
    [InlineData("""{"id":"1","space":"payments-team","group":"acme/auditors","api":"acme-payments","to":"own","person":"Thomas","at":"2026-12-23T09:00:00Z"}""")]
    [InlineData("""{"id":"1","space":"payments-team","group":" ","api":"acme-payments","to":"manage","person":"Thomas","at":"2026-12-23T09:00:00Z"}""")]
    [InlineData("""{"id":"1","space":"payments-team","group":"acme/auditors","api":"acme-payments","to":"manage","person":"Thomas","at":"yesterday"}""")]
    [InlineData("""{"id":"1","space":"payments-team","group":"acme/auditors","to":"manage","person":"Thomas","at":"2026-12-23T09:00:00Z"}""")]
    [InlineData("""{"id":"1","space":"payments-team","api":"acme-payments","to":"manage","person":"Thomas","at":"2026-12-23T09:00:00Z"}""")]
    [InlineData("""{"id":"1","space":"payments-team","group":"acme/auditors","email":"karim@acme.example","api":"acme-payments","to":"manage","person":"Thomas","at":"2026-12-23T09:00:00Z"}""")]
    public async Task A_line_it_cannot_read_stops_the_reading(string line)
    {
        Directory.CreateDirectory(Path.Combine(folder, ".access"));
        await File.WriteAllTextAsync(Path.Combine(folder, ".access", "api-rights.jsonl"), line + "\n", Token);

        await Assert.ThrowsAsync<InvalidDataException>(() => JournalOf("file").ReadAsync(Payments, Token));
    }

    [Fact]
    public async Task A_line_that_names_no_team_space_stops_the_reading_of_every_right()
    {
        Directory.CreateDirectory(Path.Combine(folder, ".access"));
        await File.WriteAllTextAsync(Path.Combine(folder, ".access", "api-rights.jsonl"),
            """{"id":"1","space":"Payments Team","group":"acme/auditors","api":"acme-payments","to":"manage","person":"Thomas","at":"2026-12-23T09:00:00Z"}""" + "\n", Token);

        await Assert.ThrowsAsync<InvalidDataException>(() => new FileApiRightJournal(folder).ReadAllAsync(Token));
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        Directory.Delete(folder, recursive: true);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private IApiRightJournalGateway JournalOf(string mode) => mode == "file"
        ? new FileApiRightJournal(folder)
        : new DatabaseApiRightJournal(new SqliteStateDatabase(SqliteSchema.AppliedIn(folder)));

    private static ApiRightDecision Decision(HeldApi on, ApiRight? from, ApiRight? to, int day) =>
        new(new ApiRightChange(on, new ApiRightReplacement(from, to)), new RoleTrace("Thomas", new DateTimeOffset(2026, 12, day, 9, 0, 0, TimeSpan.Zero)));
}
