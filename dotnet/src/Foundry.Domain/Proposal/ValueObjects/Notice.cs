using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

public sealed record Notice(OperationKey Operation, string Reason);
