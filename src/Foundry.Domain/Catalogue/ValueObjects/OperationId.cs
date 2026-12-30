using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The <c>operationId</c> a contract gives an operation: <c>refunds.create</c> (FR-301); for one side of a channel of an Events API, the name
/// Microcks gives its operation; for a type of a GraphQL schema or of a gRPC service, its name.
/// </summary>
public sealed record OperationId(string Text)
{
    /// <summary>The other names of the same side of a channel: those of its other operations, or of the other contract compared; for a
    /// type of a GraphQL schema, the operations that lead to it.</summary>
    public ValueList<string> Others { get; init; } = [];

    /// <summary>Whether this is one of its names.</summary>
    internal bool Names(string name) => Text == name || Others.Contains(name);
}
