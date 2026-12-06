using Foundry.Api.Shared;
using Foundry.Application.Proposal;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Api.Proposals;

/// <summary>The item a person decides on: its operation and name, and the reason of a rejection.</summary>
internal sealed record ItemDecision(string? Operation, string? ItemName, string? Reason)
{
    /// <summary>The decided item; a body without it is a bad request (400).</summary>
    public static ReviewItemKey KeyOf(ItemDecision? decision) =>
        decision is { Operation: { } operation, ItemName: { } itemName } && Given(operation) && Given(itemName)
            ? new ReviewItemKey(new OperationKey(operation), new ItemName(itemName))
            : throw new MalformedRequestException("operation and itemName are required");

    public DecisionReason DecisionReason() => new(Reason ?? string.Empty);

    internal static bool Given(string? text) => !string.IsNullOrWhiteSpace(text);
}

/// <summary>A value a person corrects on an item (E5.1): its item, its path and the new value.</summary>
internal sealed record ItemCorrection(string? Operation, string? ItemName, string? Path, string? Value)
{
    /// <summary>The correction; without its path, or with a blank value, a bad request (400): removing a value is no correction.</summary>
    public static Correction Of(ItemCorrection? body) =>
        body is { Path: { } path, Value: { } value } && ItemDecision.Given(path) && ItemDecision.Given(value)
            ? new Correction(new CorrectedPath(path), new CorrectedValue(value))
            : throw new MalformedRequestException("path and a non-blank value are required");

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
