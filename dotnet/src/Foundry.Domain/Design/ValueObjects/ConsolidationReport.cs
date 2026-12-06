using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>What a consolidation tells besides its document: its operations, the calls it left out.</summary>
public sealed record ConsolidationReport(ValueList<ConsolidatedOperation> Operations, Unread Unread)
{
    public PendingCalls Pending => Unread.Pending;

    public Omissions Omissions => Unread.Omissions;
}
