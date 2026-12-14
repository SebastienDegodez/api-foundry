using Foundry.Api.Shared;
using Foundry.Application.Proposal;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Api.Proposals;

/// <summary>The item a person decides on: its operation and name, and the reason of a rejection.</summary>
internal sealed record ItemDecision(string? Operation, string? ItemName, string? Reason)
{
    /// <summary>The decided item; a body without it, or with it blank, is <c>MalformedRequest</c> naming what it lacks.</summary>
    public static ReviewItemKey KeyOf(ItemDecision? decision)
    {
        MalformedRequestException.RequireGiven(("operation", decision?.Operation), ("itemName", decision?.ItemName));
        return new ReviewItemKey(new OperationKey(decision!.Operation!), new ItemName(decision.ItemName!));
    }

    public DecisionReason DecisionReason() => Reason is null ? Domain.Proposal.DecisionReason.None() : new(Reason);

}

/// <summary>A value a person corrects on an item (E5.1): its item, its path and the new value.</summary>
internal sealed record ItemCorrection(string? Operation, string? ItemName, string? Path, string? Value)
{
    /// <summary>
    /// The correction; without its path, or with a blank value, <c>MalformedRequest</c> naming it: removing a value is no
    /// correction.
    /// </summary>
    public static Correction Of(ItemCorrection? body)
    {
        MalformedRequestException.RequireGiven(("path", body?.Path), ("value", body?.Value));
        return new Correction(new CorrectedPath(body!.Path!), new CorrectedValue(body.Value!));
    }

    public ItemDecision Item() => new(Operation, ItemName, null);
}

/// <summary>The proposal after a cancelled automatic acceptance, and the withdrawal proposal it made once approved.</summary>
internal sealed record CancellationView(ProposalView Proposal, string? WithdrawalProposalId);

/// <summary>What waits for a decision in the team space, over every proposal not yet approved (E1.5).</summary>
internal sealed record OpenProposalsSummary(int OpenProposals, int PendingItems, int Values, int AiValues)
{
    public static OpenProposalsSummary Of(OpenProposalsSummaryViewModel summary) =>
        new(summary.OpenProposals, summary.PendingItems, summary.Values, summary.AiValues);
}
