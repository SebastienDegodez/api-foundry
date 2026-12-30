using Foundry.Application.ContractAudits;
using Foundry.Application.ContractAudits.Published;
using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;
using Microsoft.Extensions.Configuration;

namespace Foundry.Infrastructure.ContractCompatibility;

/// <summary>
/// The shape of a contract, an OpenAPI one, an AsyncAPI one, a GraphQL schema or that of a gRPC service, which says itself what it is
/// (<see cref="GrpcContractText"/>): a text that is none of them is refused as the first reader refuses it. A text too large for the first reader is still a GraphQL schema when its heading says so.
/// </summary>
internal sealed class ContractShapesByKind(IContractShapes openApi, IContractShapes events, IContractShapes graphQl, IContractShapes grpc) : IContractShapes
{
    /// <summary>The reader of the host.</summary>
    internal static ContractShapesByKind From(IConfiguration configuration) => new(YamlContractShapes.From(configuration), EventContractShapes.From(configuration), GraphQlContractShapes.From(configuration), GrpcContractShapes.From(configuration));

    public ContractShape Shape(string content) => Read(content, shapes => shapes.Shape(content));

    public ContractNames Names(string content) => Read(content, shapes => shapes.Names(content));

    public IReadOnlyList<string> GrpcServices(IReadOnlyList<GrpcContractFile> files) => GrpcProposedContract.ServicesOf(files);

    public string? GrpcProposal(GrpcContractChange change) => GrpcProposedContract.Of(change);

    private T Read<T>(string content, Func<IContractShapes, T> read) => GrpcContractText.Of(content) is null ? OfAnotherApi(content, read) : read(grpc);

    private T OfAnotherApi<T>(string content, Func<IContractShapes, T> read)
    {
        try
        {
            return read(openApi);
        }
        catch (ContractNotReadableException other) when (other.Reason is ContractNotReadableReason.NotOpenApi)
        {
            return OfEvents(read, other);
        }
        catch (ContractNotReadableException tooLarge) when (tooLarge.Reason is ContractNotReadableReason.TooLarge && GraphQlHeading.Of(content) is not null)
        {
            return read(graphQl);
        }
    }

    private T OfEvents<T>(Func<IContractShapes, T> read, ContractNotReadableException other)
    {
        try
        {
            return read(events);
        }
        catch (ContractNotReadableException neither) when (neither.Reason is ContractNotReadableReason.NeitherOpenApiNorAsyncApi)
        {
            return OfGraphQl(read, other);
        }
    }

    private T OfGraphQl<T>(Func<IContractShapes, T> read, ContractNotReadableException other)
    {
        try
        {
            return read(graphQl);
        }
        catch (ContractNotReadableException none) when (none.Reason is not ContractNotReadableReason.TooLarge)
        {
            throw other;
        }
    }
}
