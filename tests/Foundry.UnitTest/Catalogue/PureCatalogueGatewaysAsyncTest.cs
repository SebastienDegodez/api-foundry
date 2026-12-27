using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Design.Published;
using Foundry.Application.Proposal.Published;
using Foundry.Application.Design;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;

namespace Foundry.UnitTest.Catalogue;

/// <summary>
/// The async members of the adapters that translate a published query read in memory: each answers what the published query
/// answers, with nothing awaited.
/// </summary>
public sealed class PureCatalogueGatewaysAsyncTest
{
    private static readonly ApiIdentity Api = ApiIdentity.Of("acme-payments", "2.3.0");

    [Fact]
    public async Task Merged_examples_answer_what_the_published_query_answers()
    {
        var gateway = new ProposalMergedExamples(new NoMergedExamples());

        Assert.Empty((await gateway.MergedAsync(TestContext.Current.CancellationToken)).Examples);
    }

    [Fact]
    public async Task Proposed_apis_answer_what_the_published_query_answers()
    {
        var gateway = new ProposedApisOfTeamSpaces(new NoProposedApiList());

        Assert.Empty(await gateway.ProposedAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Counted_divergences_answer_what_the_published_query_answers()
    {
        var gateway = new TestDesignTrafficDivergences(new NoDivergenceCounts(), new StalenessThreshold(TimeSpan.FromDays(7)));
        var pass = new DateTimeOffset(2026, 12, 9, 10, 20, 0, TimeSpan.Zero);

        Assert.Empty(await gateway.CountedUntilAsync(pass, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Contract_texts_and_operations_answer_what_the_published_queries_answer()
    {
        var gateway = new PublishedContractTexts(new NoImportedContractTexts(), new NoContractOperations(), NoEventOperations.Instance);
        var token = TestContext.Current.CancellationToken;

        Assert.Null(await gateway.TextOfAsync(Api, token));
        Assert.Null(await gateway.OperationsAsync("openapi: 3.0.3", token));
        Assert.Null(await gateway.EventOperationsAsync(Api, token));
    }

    // EP-001-S24: Microcks not answering for the operations of an Events API is the catalogue's own refusal.
    [Fact]
    public async Task Microcks_not_answering_for_the_operations_of_an_Events_API_is_the_catalogue_s_refusal()
    {
        var gateway = new PublishedContractTexts(new NoImportedContractTexts(), new NoContractOperations(), new UnansweredEventOperations());

        await Assert.ThrowsAsync<CatalogueContractUnavailableException>(async () => await gateway.EventOperationsAsync(Api, TestContext.Current.CancellationToken));
    }

    private sealed class UnansweredEventOperations : IDesignEventOperations
    {
        public ValueTask<IReadOnlyList<string>> OperationsOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
            ValueTask.FromException<IReadOnlyList<string>>(new MicrocksUnavailableException());

        public ValueTask<PublishedImportedContractText?> ContractOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
            ValueTask.FromException<PublishedImportedContractText?>(new MicrocksUnavailableException());
    }

    private sealed class NoMergedExamples : IMergedExamples
    {
        public ValueTask<MergedExampleFacts> MergedAsync(CancellationToken cancellationToken) =>
            ValueTask.FromResult(new MergedExampleFacts([], ReadWhole: true));
    }

    private sealed class NoProposedApiList : IProposedApis
    {
        public ValueTask<IReadOnlyList<ProposedApi>> ProposedAsync(CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<ProposedApi>>([]);
    }

    private sealed class NoDivergenceCounts : IDesignApiDivergenceCounts
    {
        public ValueTask<IReadOnlyList<PublishedApiDivergenceCount>> CountSinceAsync(DateTimeOffset oldestKept, CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<PublishedApiDivergenceCount>>([]);
    }

    private sealed class NoImportedContractTexts : IDesignImportedContractTexts
    {
        public ValueTask<PublishedImportedContractText?> TextOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
            ValueTask.FromResult<PublishedImportedContractText?>(null);
    }

    private sealed class NoContractOperations : IContractOperations
    {
        public ContractDescription? Operations(string content) => null;
    }
}
