using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Catalogue;

/// <summary>
/// The selection of the catalogue by the filter a person chooses (FR-101), on a branch no acceptance criterion reaches: the
/// protocol filter offers REST, Events, GraphQL and gRPC by their names (<c>REST</c>, <c>EVENT</c>, <c>GRAPHQL</c>, <c>GRPC</c>), so a protocol
/// the catalogue does not know (asked by another name over HTTP, its label included) keeps no API, and each of its names keeps
/// the APIs served with it. Two services of the same name served with two protocols keep one entry, the version
/// <see cref="VersionPrecedence"/> ranks first, with its protocol (one entry per name, whatever its protocols).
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

    /// <summary>A protocol asked over HTTP by the name Microcks gives its services keeps the APIs served with it (FR-101).</summary>
    [Theory]
    [InlineData("REST", "acme-payments")]
    [InlineData("EVENT", "orders-events")]
    [InlineData("GRAPHQL", "catalog-graph")]
    [InlineData("GRPC", "acme.payments.v1.RefundService")]
    public void A_protocol_asked_by_its_Microcks_name_keeps_the_APIs_served_with_it(string protocol, string kept)
    {
        var entries = CatalogueEntries.MostRecentOf([
            Entry("acme-payments", ApiOwner.Common()),
            Entry("orders-events", ApiOwner.Common(), ApiProtocol.Events),
            Entry("catalog-graph", ApiOwner.Common(), ApiProtocol.GraphQl),
            Entry("acme.payments.v1.RefundService", ApiOwner.Common(), ApiProtocol.Grpc),
        ]);

        var listed = entries.KeptBy(new CatalogueFilter(CatalogueScope.All, new ApiProtocol(protocol)));

        Assert.Equal([kept], listed.Select(entry => entry.Api.Identity.Name.Value));
    }

    /// <summary>A REST and an Events service of the same name keep one entry: the most recent version, with its protocol.</summary>
    [Theory]
    [InlineData("1.0.0", "2.0.0", "orders · EVENT · 2.0.0")]
    [InlineData("2.0.0", "1.0.0", "orders · REST · 2.0.0")]
    public void Two_services_of_the_same_name_served_with_two_protocols_keep_one_entry_the_most_recent(string rest, string events, string kept)
    {
        var entries = CatalogueEntries.MostRecentOf([
            Entry("orders", ApiOwner.Common(), ApiProtocol.Rest, rest),
            Entry("orders", ApiOwner.Common(), ApiProtocol.Events, events),
        ]);

        var entry = Assert.Single(entries);
        Assert.Equal(kept, $"{entry.Api.Identity.Name.Value} · {entry.Api.Protocol.Name} · {entry.Api.Identity.Version.Value}");
    }

    private static CatalogueEntry Entry(string name, ApiOwner owner, ApiProtocol? protocol = null, string version = "1.0.0") =>
        new(new ServedApi(ApiIdentity.Of(name, version), protocol ?? ApiProtocol.Rest), new ApiImport(owner, new ImportDate(null)));
}
