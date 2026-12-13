using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Catalogue;

/// <summary>
/// The selection of the catalogue by the filter a person chooses (FR-101), on a branch no acceptance criterion reaches: the
/// protocol filter offers REST, Events and GraphQL by their names (<c>REST</c>, <c>EVENT</c>, <c>GRAPHQL</c>), so a protocol
/// the catalogue does not know (asked by another name over HTTP, its label included) keeps no API.
/// </summary>
public sealed class CatalogueSelectionTest
{
    [Theory]
    [InlineData("GraphQL")]
    [InlineData("rest")]
    public void A_protocol_the_catalogue_does_not_know_keeps_no_API(string protocol)
    {
        var entries = CatalogueEntries.MostRecentOf([
            Entry("acme-payments", ApiOwner.Of([new TeamSpaceId("payments-team")])),
            Entry("acme-geo", ApiOwner.Common()),
        ]);

        var kept = entries.KeptBy(new CatalogueFilter(CatalogueScope.All, new ApiProtocol(protocol)));

        Assert.Empty(kept);
    }

    private static CatalogueEntry Entry(string name, ApiOwner owner) =>
        new(new ServedApi(ApiIdentity.Of(name, "1.0.0"), ApiProtocol.Rest), new ApiImport(owner, new ImportDate(null)));
}
