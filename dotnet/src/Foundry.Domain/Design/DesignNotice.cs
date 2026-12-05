using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// What the design reports about an operation instead of inventing an example (E1.2): a reason, turned into a message
/// by the entry point.
/// </summary>
public sealed record DesignNotice(OperationKey Operation, DesignNoticeReason Reason);
