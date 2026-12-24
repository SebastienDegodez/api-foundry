using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.Stores;
using Foundry.UnitTest.ProposalAdapters;

namespace Foundry.UnitTest.Recette;

/// <summary>
/// The journal of the recette addresses (FR-502), in the file the replicas share and in the SQLite database of the instance's
/// state: each decision reads back as recorded, in order; a decision of an identifier already recorded is never kept twice; a
/// line it cannot read, or whose address is none a secret may be sent to, is skipped and told.
/// </summary>
public sealed class RecetteJournalsTest : IDisposable
{
    private static readonly ApiName Payments = new("acme-payments");
    private static readonly ApiName Orders = new("acme-orders");
    private static readonly DateTimeOffset Noon = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);

    private static readonly ApiOwner Owner = ApiOwner.Of([new TeamSpaceId("payments-team")]);

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-recette-journal-").FullName;
    private readonly List<string> skipped = [];

    public static TheoryData<string> Modes => ["file", "sqlite"];

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task Each_decision_reads_back_in_order_and_one_identifier_is_kept_once(string mode)
    {
        var (journal, read) = JournalOf(mode);
        var token = TestContext.Current.CancellationToken;
        var declared = Decision(null, "https://recette.acme.example/v2", Noon);
        var withdrawn = Decision("https://recette.acme.example/v2", null, Noon.AddDays(1));
        var other = Decision(null, "https://orders.example", Noon.AddHours(1));
        var id = new RecetteDecisionId(Guid.NewGuid());

        await journal.RecordAsync(Payments, id, declared, token);
        await journal.RecordAsync(Orders, new RecetteDecisionId(Guid.NewGuid()), other, token);
        await journal.RecordAsync(Payments, id, withdrawn, token);
        Assert.Equal("https://recette.acme.example/v2", (await journal.ReadAsync(Payments, token)).InForce(Owner)?.Value);
        await journal.RecordAsync(Payments, new RecetteDecisionId(Guid.NewGuid()), withdrawn, token);

        var decisions = await read.ReadAsync(Payments, token);
        Assert.Equal([declared, withdrawn], decisions);
        Assert.Null(decisions.InForce(Owner));
        Assert.Equal([new(Payments, declared), new(Orders, other), new(Payments, withdrawn)], await read.AboutAsync(new HashSet<ApiName> { Payments, Orders }, token));
        Assert.Equal([new(Orders, other)], await read.AboutAsync(new HashSet<ApiName> { Orders }, token));
        Assert.Empty(skipped);
    }

    [Theory]
    [InlineData("{ not json")]
    [InlineData("""{"id":"1","api":"acme-payments","from":null,"to":"http://recette.acme.example","person":"Inès","team":"payments-team","at":"2026-12-20T09:00:00Z"}""")]
    [InlineData("""{"id":"1","api":"acme-payments","from":"nowhere","to":null,"person":"Inès","team":"payments-team","at":"2026-12-20T09:00:00Z"}""")]
    [InlineData("""{"id":"1","api":"acme-payments","from":null,"to":null,"person":"Inès","team":"payments-team","at":"hier"}""")]
    [InlineData("""{"id":"1","api":"acme-payments","from":null,"to":null,"person":"Inès","at":"2026-12-20T09:00:00Z"}""")]
    public async Task A_line_it_cannot_read_is_skipped_and_told(string line)
    {
        var (journal, _) = JournalOf("file");
        Directory.CreateDirectory(Path.Combine(folder, ".catalogue"));
        await File.WriteAllTextAsync(Path.Combine(folder, ".catalogue", "recettes.jsonl"), line + "\n", TestContext.Current.CancellationToken);
        var recorded = Decision(null, "https://recette.acme.example", Noon);

        await journal.RecordAsync(Payments, new RecetteDecisionId(Guid.NewGuid()), recorded, TestContext.Current.CancellationToken);

        Assert.Equal([recorded], await journal.ReadAsync(Payments, TestContext.Current.CancellationToken));
        Assert.NotEmpty(skipped);
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        Directory.Delete(folder, recursive: true);
    }

    private (IRecetteJournalGateway Written, IKeptRecettesGateway Read) JournalOf(string mode)
    {
        if (mode == "file")
        {
            var file = new FileRecetteJournal(folder, skipped.Add);
            return (file, file);
        }

        var database = new DatabaseRecetteJournal(new SqliteStateDatabase(SqliteSchema.AppliedIn(folder)), skipped.Add);
        return (database, database);
    }

    private static RecetteDecision Decision(string? from, string? to, DateTimeOffset at) => new(
        new RecetteChange(RecetteAddress.Served(from), RecetteAddress.Served(to)), new RecetteTrace(new RecetteDecider("Inès", new TeamSpaceId("payments-team")), at));
}
