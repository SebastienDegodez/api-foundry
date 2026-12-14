using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal.Published;

/// <summary>
/// Published record: what the producer of a proposal reports about one operation instead of proposing an item, as a
/// reason the entry point turns into a message (<c>NoDeclaredErrorResponse</c>, E1.2).
/// </summary>
public sealed record SubmittedNotice(OperationKey Operation, string Reason);
