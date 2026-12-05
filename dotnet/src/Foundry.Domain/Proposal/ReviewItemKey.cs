using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

public sealed record ReviewItemKey(OperationKey Operation, ItemName ItemName);
