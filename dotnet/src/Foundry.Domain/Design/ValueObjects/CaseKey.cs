using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// A class of observed calls, <c>traffic.dedup v1</c> (E2.16): the operation they matched and their signature. It holds
/// only the contract's own values (its enumerated values) and the four partitions, never an observed text, so its size
/// is bounded by the contract.
/// </summary>
internal sealed record CaseKey(OperationKey Operation, CaseSignature Signature);
