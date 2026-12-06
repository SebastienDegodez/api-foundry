using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>The operation a scenario is linked to, and the origin of the link (<c>tag</c>, <c>reference</c>, <c>pattern</c>) (E1.3).</summary>
public sealed record OperationLink(OperationKey Operation, LinkOrigin Origin);
