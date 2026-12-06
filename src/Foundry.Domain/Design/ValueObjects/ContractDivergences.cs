using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The divergences between a contract and its traffic (E2.9, E2.11), operation by operation in contract order: only an
/// operation some call reached and that diverges; an operation no call reached is never listed (E2.10).
/// </summary>
public sealed record ContractDivergences(ValueList<DivergentOperation> Operations);
