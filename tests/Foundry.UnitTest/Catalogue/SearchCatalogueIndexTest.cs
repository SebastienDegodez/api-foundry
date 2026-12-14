using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Shared.Contract;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Catalogue;

/// <summary>
/// The index of the internal view the search keeps in memory (EP-001-S05, Q3), in the branches the scenarios cannot reach:
/// a search between the write of the catalogue and that of the operations of its APIs, the index kept while the pass does
/// not change, the APIs without contract, a text of no word, and no catalogue yet.
/// </summary>
public sealed class SearchCatalogueIndexTest
{
    private static readonly DateTimeOffset Pass = new(2026, 12, 13, 10, 50, 0, TimeSpan.Zero);
    private static readonly ApiIdentity Payments = ApiIdentity.Of("acme-payments", "2.2.0");

    private readonly KeptCatalogue catalogue = new();
    private readonly CountedOperations operations = new();

    [Fact]
    public async Task An_API_whose_operations_were_not_kept_yet_when_the_index_was_built_is_found_once_they_are()
    {
        var search = new SearchCatalogueUseCase(catalogue, operations);
        catalogue.Write(InternalCatalogue.Of([Entry(Payments)], Pass));

        Assert.Equal([CatalogueSearchResultKind.Api], (await search.HandleAsync(new SearchCatalogueQuery("acme"), TestContext.Current.CancellationToken)).Results.Select(result => result.Kind));
        Assert.Empty((await search.HandleAsync(new SearchCatalogueQuery("split"), TestContext.Current.CancellationToken)).Results);

        operations.Write(Payments, Described("refunds.split", "refundId"), new OperationsTraffic(Pass, []));

        Assert.Equal(
            [(CatalogueSearchResultKind.Operation, "refunds.split", (string?)null)],
            (await search.HandleAsync(new SearchCatalogueQuery("split"), TestContext.Current.CancellationToken)).Results.Select(result => (result.Kind, result.Operation, result.Field)));
    }

    [Fact]
    public async Task The_index_of_a_pass_is_built_once_while_its_APIs_have_their_operations()
    {
        var search = new SearchCatalogueUseCase(catalogue, operations);
        catalogue.Write(InternalCatalogue.Of([Entry(Payments)], Pass));
        operations.Write(Payments, Described("refunds.split", "refundId"), new OperationsTraffic(Pass, []));

        await search.HandleAsync(new SearchCatalogueQuery("refunds"), TestContext.Current.CancellationToken);
        await search.HandleAsync(new SearchCatalogueQuery("refundId"), TestContext.Current.CancellationToken);

        Assert.Equal(1, operations.Reads);
        catalogue.Write(InternalCatalogue.Of([Entry(Payments)], Pass.AddMinutes(10)));
        Assert.Single((await search.HandleAsync(new SearchCatalogueQuery("split"), TestContext.Current.CancellationToken)).Results);
        Assert.Equal(2, operations.Reads);
    }

    [Fact]
    public async Task An_API_without_contract_is_found_by_its_name_without_reading_operations()
    {
        var search = new SearchCatalogueUseCase(catalogue, operations);
        var proposal = new ContractProposal(new Foundry.Domain.Catalogue.ProposalReview(ProposalReviewState.InReview, new ReviewDates(Pass, null)), new ProposedShape([]));
        catalogue.Write(InternalCatalogue.Of(
            CatalogueEntries.Of([CatalogueEntry.WithoutContract(new ServedApi(ApiIdentity.Of("label-printer", "0.1.0"), ApiProtocol.Rest), ApiOwner.Common(), proposal)], []),
            new CataloguePass(Pass, VersionComparisons.None)));

        Assert.Equal("label-printer", Assert.Single((await search.HandleAsync(new SearchCatalogueQuery("label"), TestContext.Current.CancellationToken)).Results).Api.Name.Value);
        Assert.Single((await search.HandleAsync(new SearchCatalogueQuery("printer"), TestContext.Current.CancellationToken)).Results);
        Assert.Equal(0, operations.Reads);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" -/. ")]
    public async Task A_text_of_no_word_finds_nothing_and_reads_nothing(string text)
    {
        catalogue.Write(InternalCatalogue.Of([Entry(Payments)], Pass));

        Assert.Same(CatalogueSearchViewModel.None, await new SearchCatalogueUseCase(catalogue, operations).HandleAsync(new SearchCatalogueQuery(text), TestContext.Current.CancellationToken));
        Assert.Equal(0, operations.Reads);
    }

    [Fact]
    public async Task Before_the_first_pass_nothing_is_found()
    {
        Assert.Same(CatalogueSearchViewModel.None, await new SearchCatalogueUseCase(catalogue, operations).HandleAsync(new SearchCatalogueQuery("acme"), TestContext.Current.CancellationToken));
    }

    private static CatalogueEntry Entry(ApiIdentity api) =>
        new(new ServedApi(api, ApiProtocol.Rest), new ApiImport(ApiOwner.Of([new TeamSpaceId("payments-team")]), new ImportDate(Pass)));

    private static CatalogueOperationDescription Described(string operation, string field) =>
        new([new CatalogueOperation("POST /refunds/{refundId}/split", operation, null, [
            new CatalogueField(field, "path", new CatalogueFieldType("string", null, null, null), true, new CatalogueFieldRules([], null, null, null, null, null, null, null)),
            new CatalogueField(field, "query", new CatalogueFieldType("string", null, null, null), false, new CatalogueFieldRules([], null, null, null, null, null, null, null))])]);

    /// <summary>The operations kept per API, counting the readings.</summary>
    private sealed class CountedOperations : IApiOperationsStoreGateway
    {
        private readonly Dictionary<ApiIdentity, CatalogueOperationDescription> kept = [];

        public int Reads { get; private set; }

        public void Write(ApiIdentity api, CatalogueOperationDescription operations, OperationsTraffic traffic) => kept[api] = operations;

        public CatalogueOperationDescription? Read(ApiIdentity api)
        {
            Reads++;
            return kept.GetValueOrDefault(api);
        }

        public OperationsTraffic? TrafficOf(ApiIdentity api) => null;

        public Task WriteAsync(ApiIdentity api, CatalogueOperationDescription operations, OperationsTraffic traffic, CancellationToken cancellationToken)
        {
            Write(api, operations, traffic);
            return Task.CompletedTask;
        }

        public Task<CatalogueOperationDescription?> ReadAsync(ApiIdentity api, CancellationToken cancellationToken) => Task.FromResult(Read(api));

        public Task<OperationsTraffic?> TrafficOfAsync(ApiIdentity api, CancellationToken cancellationToken) => Task.FromResult(TrafficOf(api));
    }
}
