using Foundry.Application.ContractAudits;
using Foundry.Application.ContractAudits.Published;
using Foundry.Domain.Contract;
using Microsoft.Extensions.Configuration;

namespace Foundry.Infrastructure.ContractCompatibility;

/// <summary>
/// The shape of a contract, an OpenAPI one, an AsyncAPI one or a GraphQL schema: a text that is none of them is refused as the first reader
/// refuses it. A text too large for the first reader is still a GraphQL schema when its heading says so.
/// </summary>
internal sealed class ContractShapesByKind(IContractShapes openApi, IContractShapes events, IContractShapes graphQl) : IContractShapes
{
    /// <summary>The reader of the host.</summary>
    internal static ContractShapesByKind From(IConfiguration configuration) => new(YamlContractShapes.From(configuration), EventContractShapes.From(configuration), GraphQlContractShapes.From(configuration));

    public ContractShape Shape(string content) => Read(content, shapes => shapes.Shape(content));

    public ContractNames Names(string content) => Read(content, shapes => shapes.Names(content));

    private T Read<T>(string content, Func<IContractShapes, T> read)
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
