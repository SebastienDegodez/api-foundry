using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The operation a link leads to: by its <c>operationId</c>, or by a local <c>operationRef</c> read as an operation key.
/// Each is null when the link does not lead there.
/// </summary>
public sealed record LinkTarget(string? Identifier, OperationKey? Operation);
