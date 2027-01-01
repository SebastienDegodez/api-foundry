namespace Foundry.Application.ContractAudits.Published;

/// <summary>
/// What a contract text is (FR-301): the name of its API, its version, the print of its shape and version, and its
/// operations.
/// </summary>
public sealed record IdentifiedContract(string Name, string Version, string Print, IReadOnlyList<IdentifiedOperation> Operations)
{
    /// <summary>Whether it is the contract of an Events API, an AsyncAPI one.</summary>
    public bool OfEvents { get; init; }

    /// <summary>Whether it is the schema of a GraphQL API.</summary>
    public bool OfGraphQl { get; init; }

    /// <summary>Whether it is the contract of a gRPC service, its <c>.proto</c> files.</summary>
    public bool OfGrpc { get; init; }
}

/// <summary>
/// An operation of a contract: its verb and path (<c>POST /refunds</c>) and its <c>operationId</c>, none when the contract gives none; the
/// side of a channel of an Events API (<c>SEND orders/created</c>) and the name Microcks gives its operation.
/// </summary>
public sealed record IdentifiedOperation(string Key, string? Id);
