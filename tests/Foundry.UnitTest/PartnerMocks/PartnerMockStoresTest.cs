using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.Stores;
using Foundry.UnitTest.ProposalAdapters;

namespace Foundry.UnitTest.PartnerMocks;

/// <summary>
/// The mocks last written for the partner companies and the declarations of the sandbox repository (FR-604), in the folder the
/// replicas share and in the SQLite database: mocks read back as written, one document per partnership; a document that cannot be
/// read is none, and told; the last declaration alone is in force, and one that cannot be read never lets a former one be.
/// </summary>
public sealed class PartnerMockStoresTest : IDisposable
{
    private static readonly PartnerCompanyId Lumen = new("lumen-bank");
    private static readonly DateTimeOffset Asked = new(2026, 12, 9, 14, 0, 0, TimeSpan.Zero);

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-partner-mocks-").FullName;
    private readonly List<string> skipped = [];
    private SqliteStateDatabase? database;

    public static TheoryData<string> Modes => ["file", "sqlite"];

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task The_mocks_of_a_company_read_back_as_written_and_are_replaced_whole(string mode)
    {
        var store = StoreOf(mode);
        Assert.Null(await store.MocksOfAsync(Lumen, Token));

        await store.WriteAsync(Lumen, Mocks("acme-payments", "acme-orders"), Token);
        var first = await store.MocksOfAsync(Lumen, Token);
        await store.WriteAsync(Lumen, Mocks("acme-orders"), Token);

        Assert.Equal(Mocks("acme-payments", "acme-orders"), first);
        Assert.Equal(Mocks("acme-orders"), await StoreOf(mode).MocksOfAsync(Lumen, Token));
        Assert.Null(await store.MocksOfAsync(new PartnerCompanyId("norda-bank"), Token));
        Assert.Empty(skipped);
    }

    [Theory]
    [InlineData("{")]
    [InlineData("{\"company\":\"norda-bank\",\"mocks\":[]}")]
    [InlineData("{\"company\":\"lumen-bank\",\"mocks\":[{\"api\":\"acme-payments\"}]}")]
    public async Task Mocks_that_cannot_be_read_are_none_and_told(string document)
    {
        await StoreOf("file").WriteAsync(Lumen, Mocks(), Token);
        await File.WriteAllTextAsync(Path.Combine(folder, ".catalogue", "partner-mocks", "lumen-bank.json"), document, Token);

        Assert.Null(await StoreOf("file").MocksOfAsync(Lumen, Token));
        Assert.Single(skipped);
    }

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task The_last_declaration_is_in_force_and_one_identifier_is_kept_once(string mode)
    {
        var journal = JournalOf(mode);
        Assert.Null(await journal.CurrentAsync(Token));
        var (first, second) = (Declared("acme-org/former"), Declared("acme-org/sandbox"));
        var id = new SandboxDeclarationId(Guid.NewGuid());

        await journal.RecordAsync(id, first, Token);
        await journal.RecordAsync(new SandboxDeclarationId(Guid.NewGuid()), second, Token);
        await journal.RecordAsync(id, first, Token);

        Assert.Equal(second, await JournalOf(mode).CurrentAsync(Token));
    }

    [Theory]
    [InlineData("{\"id\":\"1\"}")]
    [InlineData("not json")]
    [InlineData("{\"id\":\"1\",\"forge\":\"github\",\"repository\":\"../x\",\"by\":\"Thomas\",\"at\":\"2026-12-09T14:00:00Z\"}")]
    public async Task A_last_declaration_that_cannot_be_read_stops_and_never_leaves_the_former_in_force(string line)
    {
        await JournalOf("file").RecordAsync(new SandboxDeclarationId(Guid.NewGuid()), Declared("acme-org/former"), Token);
        await File.AppendAllTextAsync(Path.Combine(folder, ".catalogue", "sandbox-repository.jsonl"), line + "\n", Token);

        await Assert.ThrowsAsync<InvalidDataException>(() => JournalOf("file").CurrentAsync(Token));
    }

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task The_text_of_a_contract_is_kept_apart_and_its_revision_tells_a_change_without_reading_it(string mode)
    {
        var store = OperationsOf(mode);
        var texts = (IKeptContractTextsGateway)store;
        var api = ApiIdentity.Of("acme-payments", "2.3.0");
        var none = await texts.RevisionAsync(Token);
        await KeepAsync("first text");
        var first = await texts.RevisionAsync(Token);

        Assert.Equal("first text", await texts.TextOfAsync(api, Token));
        Assert.Null(await texts.TextOfAsync(ApiIdentity.Of("acme-payments", "2.4.0"), Token));
        Assert.Equal(first, await texts.RevisionAsync(Token));
        Assert.Null((await store.ReadAsync(api, Token))!.Text);
        await KeepAsync("another text");
        var second = await texts.RevisionAsync(Token);
        await KeepAsync(null);

        Assert.Null(await texts.TextOfAsync(api, Token));
        Assert.Equal(4, new HashSet<string> { none, first, second, await texts.RevisionAsync(Token) }.Count);
        Assert.Empty(skipped);

        Task KeepAsync(string? text) => store.WriteAsync(api, new CatalogueOperationDescription([]) { Text = text }, new OperationsTraffic(Asked, []), [], Token);
    }

    // The mocks of the partners and the pages go on with the last contract described; the score alone reads the other one.
    [Theory]
    [MemberData(nameof(Modes))]
    public async Task A_contract_that_cannot_be_described_is_kept_beside_the_last_one_that_was_until_another_is(string mode)
    {
        var store = OperationsOf(mode);
        var texts = (IKeptContractTextsGateway)store;
        var (api, next) = (ApiIdentity.Of("acme-payments", "2.3.0"), ApiIdentity.Of("acme-payments", "2.4.0"));
        await DescribeAsync(api, "described");
        var revision = await texts.RevisionAsync(Token);

        await store.KeepUndescribedAsync(api, "broken", Token);
        Assert.Equal(("described", "broken"), (await texts.TextOfAsync(api, Token), await texts.UndescribedOfAsync(api, Token)));
        Assert.Equal(revision, await texts.RevisionAsync(Token));

        await store.KeepUndescribedAsync(next, "broken again", Token);
        Assert.Equal((null, "broken again"), (await texts.UndescribedOfAsync(api, Token), await texts.UndescribedOfAsync(next, Token)));
        Assert.NotNull(await store.ReadAsync(api, Token));

        await DescribeAsync(next, "corrected");
        Assert.Equal(("corrected", null), (await texts.TextOfAsync(next, Token), await texts.UndescribedOfAsync(next, Token)));

        Task DescribeAsync(ApiIdentity described, string text) => store.WriteAsync(described, new CatalogueOperationDescription([]) { Text = text }, new OperationsTraffic(Asked, []), [], Token);
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        Directory.Delete(folder, recursive: true);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private SqliteStateDatabase Database => database ??= new SqliteStateDatabase(SqliteSchema.AppliedIn(folder));

    private IPartnerMockStoreGateway StoreOf(string mode) => mode == "file"
        ? new FilePartnerMockStore(folder, skipped.Add)
        : new DatabasePartnerMockStore(Database, skipped.Add);

    private IApiOperationsStoreGateway OperationsOf(string mode) => mode == "file"
        ? new FileApiOperationsStore(folder, skipped.Add)
        : new SqliteApiOperationsStore(Database, skipped.Add);

    private ISandboxRepositoryJournalGateway JournalOf(string mode) => mode == "file"
        ? new FileSandboxRepositoryJournal(folder)
        : new DatabaseSandboxRepositoryJournal(Database);

    private static SandboxRepository Declared(string name) => new(new RepositoryName(Forge.GitHub, name), new PartnerDecisionTrace(new PartnerDecider("Thomas"), Asked));

    private static Application.Catalogue.PartnerMocks Mocks(params string[] apis) => new(apis.Select(api => new PartnerMock(
        new ApiName(api), PartnerMockName.Of(new ApiName(api), Lumen),
        new PartnerMockFiles(new ApiVersion("2.3.0"), "{\"é\":\"« 1 »\"}\n", "operations: {}\n", new PartnerMockCounts(14, 12)),
        new PartnerMockDates(Asked, Asked.AddMinutes(-3)))
    { SinceDecision = [new BlobId("a"), new BlobId("b")] }).ToValueList())
    { WrittenFrom = new PartnerMockPrint("c") };
}
