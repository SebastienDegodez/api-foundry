using Foundry.Application.Design;
using Foundry.Application.Design.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Microcks;

namespace Foundry.UnitTest.TrafficCounts;

/// <summary>
/// What Foundry keeps of Microcks and reads in its place while it does not answer, on the cases no scenario of the traffic counts
/// reaches: one contract Microcks does not give, what is not asked nor written twice, the protocols.
/// </summary>
public sealed class MicrocksLastReadingTest
{
    private static readonly ApiIdentity Payments = ApiIdentity.Of("acme-payments", "2.3.0");
    private static readonly ApiIdentity Ledger = ApiIdentity.Of("payments-ledger", "1.0");
    private static readonly ApiIdentity Events = ApiIdentity.Of("acme-events", "1.0.0");

    private readonly InMemoryMicrocksDocuments documents = new();
    private readonly AskedMicrocks microcks = new();
    private readonly MicrocksLastReading lastReading;
    private readonly MicrocksOrLastReading read;

    public MicrocksLastReadingTest()
    {
        lastReading = new MicrocksLastReading(documents);
        read = new MicrocksOrLastReading(microcks, lastReading);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_contract_Microcks_does_not_give_leaves_the_one_read_before_and_the_others_are_read(bool notSupported)
    {
        await KeepAsync();
        microcks.Refused[Payments] = notSupported ? new ContractNotSupportedException("acme-payments") : new MicrocksUnavailableException();
        microcks.Text = "corrected";

        await KeepAsync();

        Assert.Equal(("first", "corrected"), ((await lastReading.ContractOfAsync(Payments, Stop))?.Content, (await lastReading.ContractOfAsync(Ledger, Stop))?.Content));
    }

    [Fact]
    public async Task A_contract_Microcks_holds_no_more_leaves_the_one_read_before()
    {
        await KeepAsync();
        microcks.Text = null;

        await KeepAsync();

        Assert.Equal("first", (await lastReading.ContractOfAsync(Payments, Stop))?.Content);
    }

    [Fact]
    public async Task Only_the_contracts_of_the_REST_APIs_are_read()
    {
        await KeepAsync();

        Assert.Equal([Payments, Ledger], microcks.Asked);
    }

    [Fact]
    public async Task A_reading_that_changes_nothing_writes_nothing()
    {
        await KeepAsync();
        var writes = documents.Writes;

        await KeepAsync();

        Assert.Equal((3, 3), (writes, documents.Writes));
    }

    [Fact]
    public async Task A_document_nobody_can_read_is_told()
    {
        var told = new List<string>();
        await documents.WriteAsync("apis", "{ torn", Stop);

        Assert.Empty(await new MicrocksLastReading(documents, told.Add).ApisAsync(Stop));

        Assert.Contains("apis", Assert.Single(told), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Two_APIs_whose_names_and_versions_read_alike_keep_each_their_contract()
    {
        var (second, other) = (ApiIdentity.Of("payments", "21.0"), ApiIdentity.Of("payments2", "1.0"));
        await lastReading.KeepContractAsync(second, new ContractDocument("payments.yaml", "payments"), Stop);
        await lastReading.KeepContractAsync(other, new ContractDocument("payments2.yaml", "payments2"), Stop);

        Assert.Equal("payments", (await lastReading.ContractOfAsync(second, Stop))?.Content);
    }

    [Fact]
    public async Task A_contract_kept_without_its_text_counts_as_never_read()
    {
        await KeepAsync();
        foreach (var id in documents.Ids)
        {
            await documents.WriteAsync(id, "{}", Stop);
        }

        Assert.Null(await lastReading.ContractOfAsync(Payments, Stop));
    }

    [Fact]
    public async Task While_Microcks_answers_it_is_read_and_not_its_last_reading()
    {
        await KeepAsync();
        microcks.Text = "corrected";
        microcks.Apis = [ImportedApi.Of(Payments)];

        Assert.Equal([Payments], (await read.ServedApisAsync(Stop)).Select(api => api.Api));
        Assert.Equal([Payments], (await read.ImportedApisAsync(Stop)).Select(api => api.Api));
        Assert.Equal("corrected", (await read.ContractOfAsync(Payments, Stop))?.Content);
    }

    [Fact]
    public async Task While_Microcks_does_not_give_its_APIs_none_of_its_contracts_is_asked_until_it_gives_them_again()
    {
        await KeepAsync();
        microcks.Asked.Clear();
        microcks.Silent = true;

        Assert.Equal([Payments, Events, Ledger], (await read.ServedApisAsync(Stop)).Select(api => api.Api));
        Assert.Equal([Payments, Ledger], (await read.ImportedApisAsync(Stop)).Select(api => api.Api));
        Assert.Equal("first", (await read.ContractOfAsync(Payments, Stop))?.Content);
        Assert.Empty(microcks.Asked);

        microcks.Silent = false;
        await read.ServedApisAsync(Stop);
        await read.ContractOfAsync(Payments, Stop);
        Assert.Equal([Payments], microcks.Asked);
    }

    [Fact]
    public async Task A_contract_Microcks_does_not_give_and_never_gave_is_one_it_does_not_hold()
    {
        microcks.Refused[Payments] = new MicrocksUnavailableException();

        Assert.Null(await read.ContractOfAsync(Payments, Stop));
    }

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    private Task KeepAsync() => new KeepMicrocksReadingUseCase(microcks, lastReading).HandleAsync(new KeepMicrocksReadingCommand(PassId.New()), Stop);

    /// <summary>A Microcks that tells which contracts it was asked for, and refuses those it is told to.</summary>
    private sealed class AskedMicrocks : IMicrocksContractsGateway
    {
        public IReadOnlyList<ImportedApi> Apis { get; set; } =
            [ImportedApi.Of(Payments), ImportedApi.Of(Events) with { Protocol = ImportedApiProtocol.Events }, ImportedApi.Of(Ledger)];

        public string? Text { get; set; } = "first";

        public bool Silent { get; set; }

        public Dictionary<ApiIdentity, Exception> Refused { get; } = [];

        public List<ApiIdentity> Asked { get; } = [];

        public ValueTask<IReadOnlyList<ImportedApi>> ServedApisAsync(CancellationToken cancellationToken) =>
            Silent ? throw new MicrocksUnavailableException() : ValueTask.FromResult(Apis);

        public ValueTask<IReadOnlyList<ImportedApi>> ImportedApisAsync(CancellationToken cancellationToken) => ServedApisAsync(cancellationToken);

        public ValueTask<ContractDocument?> ContractOfAsync(ApiIdentity api, CancellationToken cancellationToken)
        {
            Asked.Add(api);
            return Refused.TryGetValue(api, out var refusal)
                ? throw refusal
                : ValueTask.FromResult(Text is { } text ? new ContractDocument(api.Name.Value + ".yaml", text) : null);
        }
    }
}
