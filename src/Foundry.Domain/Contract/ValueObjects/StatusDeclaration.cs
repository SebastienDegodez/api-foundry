using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Contract;

/// <summary>
/// A response added to an operation the traffic answers with a status it does not declare (E2.10, E1.15): the
/// operation, as the contract writes it, and the response, « Observed response ».
/// </summary>
public sealed record StatusDeclaration(OperationKey Operation, AddedResponse Response) : IContractEdit;
