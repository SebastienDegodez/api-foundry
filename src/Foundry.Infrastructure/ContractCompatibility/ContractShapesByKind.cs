using Foundry.Application.ContractAudits;
using Foundry.Application.ContractAudits.Published;
using Foundry.Domain.Contract;
using Microsoft.Extensions.Configuration;

namespace Foundry.Infrastructure.ContractCompatibility;

/// <summary>The shape of a contract, an OpenAPI one or an AsyncAPI one: a text that is neither is refused as the first reader refuses it.</summary>
internal sealed class ContractShapesByKind(IContractShapes openApi, IContractShapes events) : IContractShapes
{
    /// <summary>The reader of the host.</summary>
    internal static ContractShapesByKind From(IConfiguration configuration) => new(YamlContractShapes.From(configuration), EventContractShapes.From(configuration));

    public ContractShape Shape(string content) => Read(shapes => shapes.Shape(content));

    public ContractNames Names(string content) => Read(shapes => shapes.Names(content));

    private T Read<T>(Func<IContractShapes, T> read)
    {
        try
        {
            return read(openApi);
        }
        catch (ContractNotReadableException other) when (other.Reason is ContractNotReadableReason.NotOpenApi)
        {
            return OfEvents(read, other);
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
            throw other;
        }
    }
}
