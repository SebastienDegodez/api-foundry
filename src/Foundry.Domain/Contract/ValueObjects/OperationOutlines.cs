using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Contract;

/// <summary>The operations of a contract, in contract order (E1.9).</summary>
public sealed record OperationOutlines(ValueList<OperationOutline> Values);
