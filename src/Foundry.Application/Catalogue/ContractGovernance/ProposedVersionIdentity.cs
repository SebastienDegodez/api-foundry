namespace Foundry.Application.Catalogue;

/// <summary>
/// What a proposed contract text is, as the comparison of proposed versions reads it (FR-301): the name of its API, its
/// version, the print of its shape and its operations, each one by its key and its <c>operationId</c>, none when the
/// contract gives none.
/// </summary>
public sealed record ProposedVersionIdentity(string Name, string Version, string Print, IReadOnlyList<ProposedVersionOperation> Operations)
{
    /// <summary>Whether it is the contract of an Events API, compared only with that of an Events API.</summary>
    public bool OfEvents { get; init; }

    /// <summary>Whether it is the schema of a GraphQL API.</summary>
    public bool OfGraphQl { get; init; }

    /// <summary>Whether it is the contract of a gRPC service, its <c>.proto</c> files.</summary>
    public bool OfGrpc { get; init; }
}

/// <summary>An operation of a proposed contract: its verb and path (<c>POST /refunds</c>) and its <c>operationId</c>, none when the contract gives none.</summary>
public sealed record ProposedVersionOperation(string Key, string? Id);
