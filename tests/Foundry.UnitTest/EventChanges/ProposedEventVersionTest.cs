using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Design;
using Foundry.Application.Design.Published;
using Foundry.Domain.Catalogue;
using Foundry.Domain.Contract;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ContractCompatibility;
using Foundry.UnitTest.ContractCompatibility;
using Foundry.UnitTest.GraphQlChanges;
using Foundry.UnitTest.GrpcChanges;
using static Foundry.UnitTest.EventChanges.EventContracts;

namespace Foundry.UnitTest.EventChanges;

/// <summary>
/// What a pass compares of an Events API beyond the scenarios: a version proposed by a contract of its own kind alone, the same version
/// written again told only when something of it changes or could not be compared, a contract too large told as not classified; and the
/// contract in force, the AsyncAPI one once Microcks holds no OpenAPI one.
/// </summary>
public sealed class ProposedEventVersionTest
{
    private const string OpenApi = "openapi: 3.0.3\ninfo: { title: orders-events, version: '2.0.0' }\npaths: {}\n";
    private static readonly ApiIdentity Orders = ApiIdentity.Of("orders-events", "1.0.0");

    private readonly TooLargeText large = new();

    [Theory]
    [InlineData(ImportedApiProtocol.Events, false)]
    [InlineData(ImportedApiProtocol.Rest, true)]
    public async Task A_version_is_proposed_by_a_contract_of_the_kind_of_the_API_alone(ImportedApiProtocol protocol, bool byOpenApi)
    {
        var events = Second("subscribe", Message("OrderCreated", "id"), "2.0.0");
        var inForce = protocol is ImportedApiProtocol.Events ? Second("subscribe", Message("OrderCreated", "id")) : OpenApi.Replace("2.0.0", "1.0.0", StringComparison.Ordinal);

        Assert.Equal(byOpenApi, (await ComparedAsync(inForce, OpenApi, protocol)).Any());
        Assert.Equal(!byOpenApi, (await ComparedAsync(inForce, events, protocol)).Any());
    }

    [Fact]
    public async Task The_same_version_written_in_another_version_of_AsyncAPI_proposes_nothing()
    {
        var third = Third("send", "messages: { OrderCreated: { payload: { type: object } } }");
        var second = Second("subscribe", "{ name: OrderCreated, payload: { type: object } }");

        Assert.Empty(await ComparedAsync(third, second));
        Assert.Empty(Assert.Single(await ComparedAsync(third, second.Replace("version: '1.0.0'", "version: '1.1.0'", StringComparison.Ordinal))).Outcome.Findings.Operations);
    }

    [Fact]
    public async Task The_same_version_that_changes_a_field_or_what_Foundry_does_not_compare_is_told()
    {
        var changed = Assert.Single(await ComparedAsync(Second("subscribe", Message("OrderCreated", "id", "amount")), Second("subscribe", Message("OrderCreated", "id"))));
        var uncompared = Assert.Single(await ComparedAsync(Avro("{ type: record, name: Order, fields: [] }"), Avro("{ type: record, name: Orders, fields: [] }")));

        Assert.True(changed.Breaks());
        var place = Assert.Single(uncompared.Outcome.Findings.Operations.NotCompared.Named);
        Assert.Equal(("SEND orders/created", "sends", "format", "Avro"), (place.Operation.Value, place.Site.Place.Part.Text, place.Site.Facet.Kind.Text, place.Site.Facet.Value.Text));
        Assert.Equal(["OrderCreated", "payload"], place.Site.Place.Location);
    }

    [Fact]
    public async Task A_channel_is_named_first_as_the_version_in_force_names_it_and_by_its_new_name_too()
    {
        var comparison = Assert.Single(await ComparedAsync(
            Second("subscribe", Message("OrderCreated", "id")),
            Third("send", "messages: { OrderCreated: { payload: { type: string } } }").Replace("version: '1.0.0'", "version: '2.0.0'", StringComparison.Ordinal)));

        var name = Assert.Single(comparison.Outcome.Findings.Operations).Name;
        Assert.Equal("SUBSCRIBE orders/created", name.Shown());
        Assert.Equal(["SEND onOrder"], name.Identifier!.Others);
    }

    [Fact]
    public async Task A_version_too_large_to_be_compared_is_told_as_not_classified_and_again_only_once_its_text_changes()
    {
        var proposed = Second("subscribe", Message("OrderCreated", "id"), "2.0.0");
        large.Refuse(proposed);

        var comparison = Assert.Single(await ComparedAsync(Second("subscribe", Message("OrderCreated", "id")), proposed));

        Assert.True(comparison.Outcome.Findings.Operations.Unavailable);
        Assert.Equal(new ApiVersion("2.0.0"), comparison.Versions().Proposed);
        Assert.Equal(ShapePrint.OfText(proposed).Digest, comparison.Outcome.Basis.Print.Proposed.Digest);
    }

    [Fact]
    public void A_contract_too_large_is_known_when_it_is_of_events_alone_and_its_names_can_be_read()
    {
        var events = Second("subscribe", Message("OrderCreated", "id"));
        large.Refuse(events);
        large.Refuse(OpenApi);

        var identified = new ContractIdentities(large).Identify(events)!;
        Assert.Equal(("orders-events", "1.0.0", true, ShapePrint.OfText(events).Digest), (identified.Name, identified.Version, identified.OfEvents, identified.Print));
        Assert.Equal(new IdentifiedOperation("SEND orders/created", "SUBSCRIBE orders/created"), Assert.Single(identified.Operations));
        Assert.Null(new ContractIdentities(large).Identify(OpenApi));
        var unnamed = new TooLargeShapes(new EventContractShapes());
        unnamed.Refuse(events);
        Assert.Null(new ContractIdentities(unnamed).Identify(events));
    }

    [Theory]
    [InlineData(true, true, true, "openapi")]
    [InlineData(false, true, true, "asyncapi")]
    [InlineData(false, false, true, "graphql")]
    [InlineData(false, false, false, null)]
    public async Task The_contract_in_force_is_the_OpenAPI_one_else_the_AsyncAPI_one_else_the_GraphQL_one(bool openApi, bool events, bool schema, string? expected)
    {
        var contracts = new ImportedContractsOfEveryKind(new Held(openApi ? "openapi" : null), new HeldEvents(() => events ? "asyncapi" : null), new HeldSchema(() => schema ? "graphql" : null), new HeldServices());

        var read = async () => (await contracts.InForceAsync(Orders, Token)).Content;

        if (expected is null)
        {
            await Assert.ThrowsAsync<CatalogueContractUnavailableException>(read);
            return;
        }

        Assert.Equal(expected, await read());
    }

    [Fact]
    public async Task Microcks_not_answering_is_told_as_such()
    {
        HeldSchema none = new(() => null), silent = new(() => throw new MicrocksUnavailableException());

        await Assert.ThrowsAsync<CatalogueMicrocksUnavailableException>(async () =>
            await new ImportedContractsOfEveryKind(new Held(null), new HeldEvents(() => throw new MicrocksUnavailableException()), none, new HeldServices()).InForceAsync(Orders, Token));
        await Assert.ThrowsAsync<CatalogueMicrocksUnavailableException>(async () =>
            await new ImportedContractsOfEveryKind(new Held(null), new HeldEvents(() => null), silent, new HeldServices()).InForceAsync(Orders, Token));
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private Task<VersionComparisons> ComparedAsync(string inForce, string proposed, ImportedApiProtocol protocol = ImportedApiProtocol.Events) =>
        ProposedEventPass.ComparedAsync(large, new ImportedApi(Orders, [ProposedEventPass.Repository], []) { Protocol = protocol }, inForce, proposed);

    private sealed class Held(string? content) : IImportedContracts
    {
        public ValueTask<ContractDocument> InForceAsync(ApiIdentity api, CancellationToken cancellationToken) =>
            content is null ? throw new CatalogueContractUnavailableException(new InvalidOperationException("none")) : ValueTask.FromResult(new ContractDocument("orders-events.yaml", content));
    }

    /// <summary>The real readers, but for the shape of these texts, refused as too large; their names are read.</summary>
    private sealed class TooLargeText : IContractShapes
    {
        private readonly ContractShapesByKind real = ProposedGraphQlPass.Shapes();
        private readonly HashSet<string> refused = [];

        public void Refuse(string content) => refused.Add(content);

        public ContractShape Shape(string content) => refused.Contains(content) ? throw new ContractNotReadableException(ContractNotReadableReason.TooLarge) : real.Shape(content);

        public ContractNames Names(string content) => real.Names(content);
    }
}
