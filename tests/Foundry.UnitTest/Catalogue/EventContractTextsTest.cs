using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits;
using Foundry.Application.Design;
using Foundry.Application.Design.Published;
using Foundry.Domain.Catalogue;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ContractCompatibility;

namespace Foundry.UnitTest.Catalogue;

/// <summary>The operations of an Events API come with the text of its AsyncAPI contract, which Microcks holds (#1013).</summary>
public sealed class EventContractTextsTest
{
    private static readonly ApiIdentity Orders = ApiIdentity.Of("orders-events", "1.2.0");

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("asyncapi: 3.0.0")]
    [InlineData(null)]
    public async Task The_operations_come_with_the_text_of_the_contract_Microcks_holds(string? held)
    {
        var described = await Texts(new Operations("SUBSCRIBE orders/created"), new Contracts(held)).EventOperationsAsync(Orders, Stop);

        Assert.Equal(["SUBSCRIBE orders/created"], described?.Operations.Select(operation => operation.Name));
        Assert.Equal(held, described?.Text);
        Assert.Equal(held is not null, described?.EventContractHeld);
        Assert.Equal(held is not null, described?.Channels?.Readable);
    }

    [Fact]
    public async Task A_text_that_is_no_AsyncAPI_contract_is_held_but_unreadable()
    {
        var described = await Texts(new Operations("SUBSCRIBE orders/created"), new Contracts("openapi: 3.1.0")).EventOperationsAsync(Orders, Stop);

        Assert.True(described?.EventContractHeld);
        Assert.Same(CatalogueChannels.Unreadable, described?.Channels);
    }

    [Fact]
    public async Task Without_operation_the_contract_is_not_asked() =>
        Assert.Null(await Texts(new Operations(), new Unanswered()).EventOperationsAsync(Orders, Stop));

    [Fact]
    public async Task Microcks_not_answering_for_the_contract_is_the_catalogue_s_refusal() =>
        await Assert.ThrowsAsync<CatalogueContractUnavailableException>(
            async () => await Texts(new Operations("SUBSCRIBE orders/created"), new Unanswered()).EventOperationsAsync(Orders, Stop));

    [Fact]
    public async Task The_text_and_the_operations_of_an_OpenAPI_contract_are_those_read_without_it()
    {
        var texts = Texts(new Operations(), new Unanswered());

        Assert.Equal("openapi: 3.1.0", (await texts.TextOfAsync(Orders, Stop))?.Content);
        Assert.Equal(["GET /orders"], (await texts.OperationsAsync("openapi: 3.1.0", Stop))?.Operations.Select(operation => operation.Name));
    }

    private static TextsWithEventContracts Texts(IApiContractTextsGateway operations, IMicrocksEventContractsGateway microcks) =>
        new(operations, new EventContractsOfDesign(microcks), new ContractChannelsDescriptions(new YamlChannelDescriptions()));

    private sealed class Operations(params string[] served) : IApiContractTextsGateway
    {
        public ValueTask<ImportedContractText?> TextOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
            ValueTask.FromResult<ImportedContractText?>(new ImportedContractText("openapi.yaml", "openapi: 3.1.0"));

        public ValueTask<CatalogueOperationDescription?> OperationsAsync(string content, CancellationToken cancellationToken) =>
            ValueTask.FromResult<CatalogueOperationDescription?>(Described("GET /orders"));

        public ValueTask<CatalogueOperationDescription?> EventOperationsAsync(ApiIdentity api, CancellationToken cancellationToken) =>
            ValueTask.FromResult(served.Length == 0 ? null : Described(served));

        private static CatalogueOperationDescription Described(params string[] names) =>
            new([.. names.Select(name => new CatalogueOperation(name, null, null, []))]);
    }

    private sealed class Contracts(string? held) : IMicrocksEventContractsGateway
    {
        public ValueTask<ContractDocument?> EventContractOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
            ValueTask.FromResult(held is null ? null : new ContractDocument("asyncapi.yaml", held));
    }

    private sealed class Unanswered : IMicrocksEventContractsGateway
    {
        public ValueTask<ContractDocument?> EventContractOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
            ValueTask.FromException<ContractDocument?>(new MicrocksUnavailableException());
    }
}
