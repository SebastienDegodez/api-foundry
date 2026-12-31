using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ClientGeneration;
using Foundry.UnitTest.Catalogue;

namespace Foundry.UnitTest.ClientGeneration;

/// <summary>
/// For which APIs an administrator gives an SDK repository (EP-007): those with a contract, a private one included, since the administrator gives
/// what its team asked of them; not one whose contract is only proposed, which no SDK can be generated from.
/// </summary>
public sealed class SdkGiftSourcesTest
{
    private static readonly ApiName Ledger = new("acme-ledger");

    private static readonly InternalCatalogue Kept = InternalCatalogue.Of(
    [
        new CatalogueEntry(new ServedApi(ApiIdentity.Of("acme-ledger", "1.0.0"), ApiProtocol.Rest), new ApiImport(ApiOwner.Of([new TeamSpaceId("payments-team")]), new ImportDate(PassClock.Now))),
        CatalogueEntry.WithoutContract(new ServedApi(ApiIdentity.Of("loyalty-points", "0.1.0"), ApiProtocol.Rest), ApiOwner.Common(),
            new ContractProposal(new Domain.Catalogue.ProposalReview(ProposalReviewState.InReview, new ReviewDates(PassClock.Now, null)), new ProposedShape([]))),
    ], PassClock.Now);

    [Theory]
    [InlineData("acme-ledger", true)]
    [InlineData("loyalty-points", false)]
    [InlineData("acme-absent", false)]
    public async Task An_API_has_a_contract_when_it_is_not_only_proposed_even_private(string api, bool expected)
    {
        var sources = new SdkGiftSources(OfferedLanguages.All, null!, new CatalogueApiProvenances(new VisibleKeptCatalogue(new KeptCatalogue(Kept), new LedgerIsPrivate())));

        Assert.Equal(expected, await sources.HasContractAsync(new ApiName(api), TestContext.Current.CancellationToken));
    }

    private sealed class LedgerIsPrivate : IKeptVisibilitiesGateway
    {
        private static readonly VisibilityDecisions Private = VisibilityDecisions.Of([new VisibilityDecision(
            new VisibilityChange(ApiVisibility.Internal, ApiVisibility.Private), new VisibilityTrace(new VisibilityDecider("Inès", new TeamSpaceId("payments-team")), PassClock.Now))]);

        public Task<VisibilityDecisions> ReadAsync(ApiName api, CancellationToken cancellationToken) => Task.FromResult(Private);

        public Task<PrivateApis> PrivateApisAsync(CancellationToken cancellationToken) => Task.FromResult(PrivateApis.Of([KeyValuePair.Create(Ledger, Private)]));
    }
}
