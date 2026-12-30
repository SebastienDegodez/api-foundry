using System.Collections;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The protocols the catalogue knows, first-class collection (FR-101): those its protocol filter offers, in the order it
/// offers them.
/// </summary>
public sealed class ApiProtocols : IEnumerable<ApiProtocol>
{
    private readonly IReadOnlyList<ApiProtocol> protocols;

    private ApiProtocols(IEnumerable<ApiProtocol> protocols)
    {
        this.protocols = [.. protocols];
    }

    /// <summary>The protocols the catalogue knows: REST, Events, GraphQL and gRPC, offered by its filter whatever it lists (FR-101).</summary>
    public static ApiProtocols Known { get; } = new([ApiProtocol.Rest, ApiProtocol.Events, ApiProtocol.GraphQl, ApiProtocol.Grpc]);

    public IEnumerator<ApiProtocol> GetEnumerator() => protocols.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
