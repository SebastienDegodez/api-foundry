namespace Foundry.Application.Proposal;

/// <summary>Read model: the answer of a forge to a merge (E4.3): the merge commit once merged, otherwise its own words.</summary>
public sealed record ForgeMergeResult(ForgeMergeOutcome Outcome, string Words);
