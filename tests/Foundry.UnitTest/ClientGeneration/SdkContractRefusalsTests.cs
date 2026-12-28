using Foundry.Application.Catalogue;
using Foundry.Application.ClientGeneration;
using Foundry.Domain.Catalogue;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ClientGeneration;

namespace Foundry.UnitTest.ClientGeneration;

/// <summary>
/// The refusals of the catalogue, as the initialisation of an SDK repository tells them (EP-007): the catalogue's published
/// <see cref="OwnedContracts"/> tells them in its published language, and <c>CatalogueSdkSources</c> as the client generation's
/// own. An API the catalogue does not hold for the teams, or whose contract is only proposed, has no contract in force; no
/// address of Microcks, or no text in Microcks, is a contract unreadable for now.
/// </summary>
public sealed class SdkContractRefusalsTests
{
    private static readonly DateTimeOffset PassedAt = new(2026, 12, 20, 9, 0, 0, TimeSpan.Zero);
    private static readonly TeamSpaceId Payments = new("payments-team");

    [Theory]
    [InlineData("acme-orders")]
    [InlineData("acme-ledger")]
    public async Task An_API_the_catalogue_does_not_hold_or_whose_contract_is_only_proposed_has_no_contract_in_force(string api)
    {
        var refused = await Assert.ThrowsAsync<SdkContractNotInForceException>(() => Sources(new Uri("http://microcks:8080"), "contract")
            .ContractOfAsync(new ApiName(api), [Payments], TestContext.Current.CancellationToken));

        Assert.Equal((new ApiName(api), "SdkContractNotInForce"), (refused.Api, refused.Message));
    }

    [Theory]
    [InlineData(null, "contract")]
    [InlineData("http://microcks:8080", null)]
    public async Task No_address_of_Microcks_or_no_text_in_it_is_a_contract_unreadable_for_now(string? mocks, string? text)
    {
        var refused = await Assert.ThrowsAsync<SdkContractUnreadableException>(() => Sources(mocks is null ? null : new Uri(mocks), text)
            .ContractOfAsync(new ApiName("acme-payments"), [Payments], TestContext.Current.CancellationToken));

        Assert.Equal((new ApiName("acme-payments"), "SdkContractUnreadable"), (refused.Api, refused.Message));
    }

    private static CatalogueSdkSources Sources(Uri? mocks, string? text) =>
        new(new OwnedContracts(new Kept(), new Texts(text), new YamlMockServedContracts(), mocks), new PinnedKiota(), new NoKiota(), OfferedLanguages.All);

    private sealed class Kept : IKeptCatalogueGateway
    {
        public Task<InternalCatalogue?> ReadAsync(CancellationToken cancellationToken) => Task.FromResult<InternalCatalogue?>(InternalCatalogue.Of(
        [
            new CatalogueEntry(new ServedApi(ApiIdentity.Of("acme-payments", "2.3.0"), ApiProtocol.Rest), new ApiImport(ApiOwner.Of([Payments]), new ImportDate(PassedAt))),
            CatalogueEntry.WithoutContract(new ServedApi(ApiIdentity.Of("acme-ledger", "0.1.0"), ApiProtocol.Rest), ApiOwner.Of([Payments]),
                new ContractProposal(new Foundry.Domain.Catalogue.ProposalReview(ProposalReviewState.InReview, new ReviewDates(PassedAt, null)),
                    new ProposedShape([new ShapeOperation(new ShapeRoute("GET", "/entries"), [])]))),
        ], PassedAt));
    }

    private sealed class Texts(string? text) : IApiContractTextsGateway
    {
        public ValueTask<ImportedContractText?> TextOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
            ValueTask.FromResult(text is null ? null : new ImportedContractText("acme-payments-2.3.0.yaml", "openapi: 3.0.3\ninfo:\n  title: acme-payments\n  version: 2.3.0\npaths: {}\n"));

        public ValueTask<CatalogueOperationDescription?> OperationsAsync(string content, CancellationToken cancellationToken) =>
            ValueTask.FromResult<CatalogueOperationDescription?>(null);

        public ValueTask<CatalogueOperationDescription?> EventOperationsAsync(ApiIdentity api, CancellationToken cancellationToken) =>
            ValueTask.FromResult<CatalogueOperationDescription?>(null);
    }

    private sealed class NoKiota : IInstalledClientGeneratorGateway
    {
        public Task<GeneratorVersion?> VersionAsync(CancellationToken cancellationToken) => Task.FromResult<GeneratorVersion?>(null);
    }
}
