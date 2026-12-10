using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>
/// The flow without a contract a contract was proposed for: its name as the traffic gives it (<c>payment-webhooks</c>)
/// and the file its contract leaves as (<c>payment-webhooks.openapi.yaml</c>), the item a decision on it names.
/// </summary>
public sealed record ProposedFlow(TrafficFlowName Name, ItemName File)
{
    /// <summary>The operation a decision on the whole contract names: every operation of it.</summary>
    private static readonly OperationKey Whole = new("*");

    internal ReviewItemKey Item()
    {
        return new ReviewItemKey(Whole, File);
    }
}
