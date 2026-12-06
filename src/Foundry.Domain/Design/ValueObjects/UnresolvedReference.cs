using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>A reference the reader could not resolve, as written, with the operation where it appears.</summary>
public sealed record UnresolvedReference(string Reference, OperationKey Operation);
