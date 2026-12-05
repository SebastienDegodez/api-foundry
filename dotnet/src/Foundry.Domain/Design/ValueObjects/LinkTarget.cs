using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>The operation a link leads to: by its <c>operationId</c>, or by a local <c>operationRef</c> read as an operation key.</summary>
public sealed record LinkTarget(string? Identifier, OperationKey? Operation);
