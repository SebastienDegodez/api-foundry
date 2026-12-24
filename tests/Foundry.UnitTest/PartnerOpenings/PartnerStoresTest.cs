using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.Stores;
using Foundry.UnitTest.ProposalAdapters;

namespace Foundry.UnitTest.PartnerOpenings;

/// <summary>
/// The journal of the openings to partner companies and the views of the companies (FR-601), in the folder the replicas
/// share and in the SQLite database of the instance's state: each decision reads back as traced, in order, with who and
/// when; a decision of an identifier already traced is never kept twice; a view reads back as written, one per company,
/// replaced by the next pass; a line or a document it cannot read is skipped and told.
/// </summary>
public sealed class PartnerStoresTest : IDisposable
{
    private static readonly PartnerCompanyId Lumen = new("lumen-bank");
    private static readonly DateTimeOffset Pass = new(2026, 12, 10, 9, 0, 0, TimeSpan.Zero);

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-partner-stores-").FullName;
    private readonly List<string> skipped = [];

    public static TheoryData<string> Modes => ["file", "sqlite"];

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task Each_decision_reads_back_in_order_with_who_and_when_and_one_identifier_is_kept_once(string mode)
    {
        var journal = JournalOf(mode);
        var opened = Decision("acme-payments", PartnerDecisionKind.Opening, Pass);
        var closed = Decision("acme-payments", PartnerDecisionKind.Closing, Pass.AddDays(2));
        var dismissed = Decision("acme-orders", PartnerDecisionKind.Dismissal, Pass.AddDays(3));
        var id = new PartnerDecisionId(Guid.NewGuid());
        Assert.Empty(await journal.ReadAsync(Token));

        await journal.RecordAsync(id, opened, Token);
        await journal.RecordAsync(new PartnerDecisionId(Guid.NewGuid()), closed, Token);
        await journal.RecordAsync(id, closed, Token);
        await journal.RecordAsync(new PartnerDecisionId(Guid.NewGuid()), dismissed, Token);

        Assert.Equal([opened, closed, dismissed], await journal.ReadAsync(Token));
        Assert.Empty(skipped);
    }

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task Openings_and_masks_share_one_journal_and_each_reads_back_as_traced(string mode)
    {
        var journal = JournalOf(mode);
        var opened = Decision("acme-payments", PartnerDecisionKind.Opening, Pass);
        var key = new OperationKey("POST /refunds");
        PartnerMaskDecision[] masks =
        [
            Masked(new MaskedOperation(key), "refunds.create", PartnerMaskKind.Masking), Masked(new MaskedField(key, new FieldSpot("response 200", "a[].b")), null, PartnerMaskKind.Masking),
            Masked(new MaskedExample(key, "422 « refusé »"), "refunds.create", PartnerMaskKind.Masking), Masked(new MaskedOperation(key), "refunds.create", PartnerMaskKind.Lifting),
        ];
        var id = new PartnerDecisionId(Guid.NewGuid());
        Assert.Empty(await journal.ReadMasksAsync(Token));

        await journal.RecordAsync(id, masks[0], Token);
        await journal.RecordAsync(new PartnerDecisionId(Guid.NewGuid()), opened, Token);
        foreach (var mask in masks[1..])
        {
            await journal.RecordAsync(new PartnerDecisionId(Guid.NewGuid()), mask, Token);
        }

        await journal.RecordAsync(id, masks[3], Token);

        Assert.Equal([opened], await journal.ReadAsync(Token));
        Assert.Equal(masks, await journal.ReadMasksAsync(Token));
        Assert.Empty(skipped);
    }

    // The store asks while it holds the journal: each answer is admitted on all those kept before it.
    [Theory]
    [MemberData(nameof(Modes))]
    public async Task Of_answers_given_at_once_one_is_kept_and_each_other_is_decided_on_it(string mode)
    {
        PartnerDecision[] answers = [Decision("acme-payments", PartnerDecisionKind.Opening, Pass), Decision("acme-payments", PartnerDecisionKind.Dismissal, Pass)];
        var journal = JournalOf(mode);
        await journal.RecordAsync(new PartnerDecisionId(Guid.NewGuid()), Decision("acme-orders", PartnerDecisionKind.Opening, Pass), Token);

        var refusals = await Task.WhenAll(Enumerable.Range(0, 8).Select(index => Task.Run(async () => await Record.ExceptionAsync(() => journal.RecordAsync(
            new PartnerDecisionId(Guid.NewGuid()), answers[index % 2],
            decided => decided.About(answers[0].Api).Count == 0 ? true : throw new PartnerOpeningNotAwaitedException(answers[0].Api, "Lumen Bank"), Token)), Token)));

        Assert.Equal(7, refusals.Count(refusal => refusal is PartnerOpeningNotAwaitedException));
        Assert.Equal(2, (await journal.ReadAsync(Token)).Count());
    }

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task An_answer_that_is_not_new_is_not_traced(string mode)
    {
        var journal = JournalOf(mode);
        await journal.RecordAsync(new PartnerDecisionId(Guid.NewGuid()), Decision("acme-payments", PartnerDecisionKind.Opening, Pass), _ => true, Token);

        await journal.RecordAsync(new PartnerDecisionId(Guid.NewGuid()), Decision("acme-payments", PartnerDecisionKind.Opening, Pass), decided => !decided.Any(), Token);

        Assert.Single(await journal.ReadAsync(Token));
    }

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task A_view_reads_back_as_written_one_per_company_and_the_next_pass_replaces_it(string mode)
    {
        var store = StoreOf(mode);
        var first = PartnerCatalogue.Of(Lumen, [new PartnerApi(ApiIdentity.Of("acme-payments", "2.3.0"), Pass)]);
        var next = PartnerCatalogue.Of(Lumen, []);
        Assert.Null(await store.ReadAsync(Lumen, Token));

        await store.WriteAsync(new PartnerView(first), Token);
        Assert.Equal(first.Apis, (await store.ReadAsync(Lumen, Token))!.Catalogue.Apis);
        Assert.Null(await store.ReadAsync(new PartnerCompanyId("orion-credit"), Token));

        await store.WriteAsync(new PartnerView(next), Token);
        Assert.Empty((await store.ReadAsync(Lumen, Token))!.Catalogue.Apis);
    }

    [Fact]
    public async Task A_line_of_the_journal_it_cannot_read_is_skipped_and_told()
    {
        var journal = new FilePartnerDecisionJournal(folder, skipped.Add);
        Directory.CreateDirectory(Path.Combine(folder, ".catalogue"));
        await File.WriteAllTextAsync(Path.Combine(folder, ".catalogue", "partner-decisions.jsonl"), string.Join('\n',
            "{ not json",
            """{"id":"1","api":"acme-payments","company":"Lumen Bank","kind":"opening","by":"Inès","at":"2026-12-10T10:00:00Z"}""",
            """{"id":"2","api":"acme-payments","company":"lumen-bank","kind":"maybe","by":"Inès","at":"2026-12-10T10:00:00Z"}""",
            """{"id":"3","api":"acme-payments","company":"lumen-bank","kind":"opening","by":" ","at":"2026-12-10T10:00:00Z"}""",
            """{"id":"4","api":"acme-payments","company":"lumen-bank","kind":"opening","by":"Inès","at":"10/12/2026"}""",
            """{"id":"5","api":"","company":"lumen-bank","kind":"opening","by":"Inès","at":"2026-12-10T10:00:00Z"}""",
            """{"id":"7","api":"acme-payments","kind":"dismissal","by":"Inès","at":"2026-12-10T10:00:00Z"}""",
            """{"id":"6","api":"acme-payments","company":"lumen-bank","kind":"closing","by":"Inès","at":"2026-12-10T10:00:00Z"}""") + "\n", Token);

        Assert.Equal([Decision("acme-payments", PartnerDecisionKind.Closing, new DateTimeOffset(2026, 12, 10, 10, 0, 0, TimeSpan.Zero))], await journal.ReadAsync(Token));
        Assert.Equal(7, skipped.Count);
    }

    [Fact]
    public async Task An_opening_is_written_as_before_the_masks_and_a_mask_beside_it()
    {
        var journal = new FilePartnerDecisionJournal(folder, skipped.Add);
        var id = new PartnerDecisionId(Guid.Parse("00000000-0000-0000-0000-000000000001"));
        await journal.RecordAsync(id, Decision("acme-payments", PartnerDecisionKind.Opening, Pass), Token);
        await journal.RecordAsync(new PartnerDecisionId(Guid.Parse("00000000-0000-0000-0000-000000000002")),
            Masked(new MaskedField(new OperationKey("POST /refunds"), new FieldSpot("body", "note")), "refunds.create", PartnerMaskKind.Masking), Token);

        var lines = (await File.ReadAllTextAsync(JournalFile, Token)).Split('\n');

        Assert.Equal("""{"id":"00000000000000000000000000000001","api":"acme-payments","company":"lumen-bank","kind":"opening","by":"In\u00E8s","at":"2026-12-10T09:00:00Z"}""", lines[0]);
        Assert.Equal("""{"id":"00000000000000000000000000000002","api":"acme-payments","kind":"masking","by":"In\u00E8s","at":"2026-12-10T09:00:00Z","operation":"POST /refunds","operationId":"refunds.create","place":"body","field":"note"}""", lines[1]);
        Assert.Equal(string.Empty, lines[2]);
    }

    [Fact]
    public async Task A_mask_it_cannot_read_is_skipped_and_told_and_a_decision_after_a_torn_line_is_kept()
    {
        var journal = new FilePartnerDecisionJournal(folder, skipped.Add);
        Directory.CreateDirectory(Path.Combine(folder, ".catalogue"));
        await File.WriteAllTextAsync(JournalFile, string.Join('\n',
            """{"id":"1","api":"acme-payments","kind":"masking","by":"Inès","at":"2026-12-10T10:00:00Z"}""",
            """{"id":"2","api":"acme-payments","operation":"POST /refunds","field":"note","kind":"masking","by":"Inès","at":"2026-12-10T10:00:00Z"}""",
            """{"id":"3","api":"acme-payments","operation":"POST /refunds","kind":"masking","by":" ","at":"2026-12-10T10:00:00Z"}""",
            """{"id":"4","api":"acme-payments","operation":"POST /ref"""), Token);
        var mask = Masked(new MaskedOperation(new OperationKey("POST /refunds")), "refunds.create", PartnerMaskKind.Masking);

        await journal.RecordAsync(new PartnerDecisionId(Guid.NewGuid()), mask, Token);
        skipped.Clear();

        Assert.Equal([mask], await journal.ReadMasksAsync(Token));
        Assert.Equal(4, skipped.Count);
    }

    [Theory]
    [InlineData("{ not json")]
    [InlineData("""{"company":"orion-credit","apis":[]}""")]
    [InlineData("""{"company":"lumen-bank"}""")]
    [InlineData("""{"company":"lumen-bank","apis":[{"name":"acme-payments","version":"","verifiedAt":"2026-12-10T09:00:00Z"}]}""")]
    [InlineData("""{"company":"lumen-bank","apis":[{"name":"acme-payments","version":"2.3.0","verifiedAt":"10/12/2026"}]}""")]
    public async Task A_view_it_cannot_read_counts_as_none_and_is_told(string document)
    {
        var store = new FilePartnerCatalogueStore(folder, skipped.Add);
        Directory.CreateDirectory(Path.Combine(folder, ".catalogue", "partners"));
        await File.WriteAllTextAsync(Path.Combine(folder, ".catalogue", "partners", "lumen-bank.json"), document, Token);

        Assert.Null(await store.ReadAsync(Lumen, Token));
        Assert.Single(skipped);
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        Directory.Delete(folder, recursive: true);
    }

    private IPartnerDecisionJournalGateway JournalOf(string mode) => mode == "file"
        ? new FilePartnerDecisionJournal(folder, skipped.Add)
        : new DatabasePartnerDecisionJournal(new SqliteStateDatabase(SqliteSchema.AppliedIn(folder)), skipped.Add);

    private IPartnerCatalogueStoreGateway StoreOf(string mode) => mode == "file"
        ? new FilePartnerCatalogueStore(folder, skipped.Add)
        : new DatabasePartnerCatalogueStore(new SqliteStateDatabase(SqliteSchema.AppliedIn(folder)), skipped.Add);

    private string JournalFile => Path.Combine(folder, ".catalogue", "partner-decisions.jsonl");

    private static PartnerMaskDecision Masked(MaskedPart part, string? id, PartnerMaskKind kind) =>
        new(new PartnerMaskMove(new ApiMask(new ApiName("acme-payments"), new PartnerMask(part, id is null ? null : new OperationId(id))), kind), new PartnerDecisionTrace(new PartnerDecider("Inès"), Pass));

    private static PartnerDecision Decision(string api, PartnerDecisionKind kind, DateTimeOffset at) =>
        new(new PartnerMove(new PartnerOpening(new ApiName(api), Lumen), kind), new PartnerDecisionTrace(new PartnerDecider("Inès"), at));

    private static CancellationToken Token => TestContext.Current.CancellationToken;
}
