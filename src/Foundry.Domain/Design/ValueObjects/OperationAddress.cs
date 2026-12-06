namespace Foundry.Domain.Design;

/// <summary>
/// How a step names and calls an operation: its <c>operationId</c>, if the contract gives one (null otherwise), and the
/// parameters it declares.
/// </summary>
public sealed record OperationAddress(string? Identifier, DeclaredParameters Parameters);
