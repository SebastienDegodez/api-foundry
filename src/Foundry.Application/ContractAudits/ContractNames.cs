using Foundry.Application.ContractAudits.Published;

namespace Foundry.Application.ContractAudits;

/// <summary>
/// What a contract text names (FR-301): its API, by its <c>info.title</c> (empty when it gives none), and each operation,
/// by its verb and path and its <c>operationId</c>; for an Events API, by the side of its channel
/// (<c>SEND orders/created</c>) and the name Microcks gives it.
/// </summary>
public sealed record ContractNames(string Title, IReadOnlyList<IdentifiedOperation> Operations)
{
    /// <summary>Whether it is the contract of an Events API, never to be compared with that of a REST one.</summary>
    public bool OfEvents { get; init; }

    /// <summary>Whether it is the schema of a GraphQL API.</summary>
    public bool OfGraphQl { get; init; }

    /// <summary>Whether it is the contract of a gRPC service, its <c>.proto</c> files.</summary>
    public bool OfGrpc { get; init; }

    /// <summary>The <c>info.version</c> of an Events contract, or the version of a GraphQL schema, told here too since its shape may be too large to be read.</summary>
    public string Version { get; init; } = string.Empty;
}
