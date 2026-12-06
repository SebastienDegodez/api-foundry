using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Contract;

/// <summary>Where the traffic departs from a contract: the operation, as the contract writes it, and the field (E2.10).</summary>
public sealed record DepartedField(OperationKey Operation, FieldPlace Place);
