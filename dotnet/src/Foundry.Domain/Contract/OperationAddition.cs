using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Contract;

/// <summary>
/// An operation the traffic uses and the contract does not document, added to it in the « add the new operations » mode
/// (E2.13, E1.15): its method and path, and what it declares.
/// </summary>
public sealed record OperationAddition(OperationKey Operation, AddedOperation Addition) : IContractEdit;
