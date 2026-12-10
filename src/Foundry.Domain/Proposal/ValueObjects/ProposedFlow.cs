using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>
/// The flow without a contract a contract was proposed for: its name as the traffic gives it (<c>payment-webhooks</c>)
/// and the file its contract leaves as (<c>payment-webhooks.openapi.yaml</c>), the item a decision on it names.
/// </summary>
public sealed record ProposedFlow(TrafficFlowName Name, ItemName File)
{
    /// <summary>The item a decision on the whole contract names: every operation of it (<c>*</c>) in its file.</summary>
    internal ReviewItemKey Item()
    {
        return new ReviewItemKey(new OperationKey("*"), File);
    }
}
