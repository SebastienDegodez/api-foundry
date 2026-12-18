namespace Foundry.Domain.Catalogue;

/// <summary>A change of a comparison with the operation it changes, named by its <c>operationId</c> when it has one (FR-301, FR-304).</summary>
public sealed record NamedChange(OperationName Operation, OperationChange Change);
