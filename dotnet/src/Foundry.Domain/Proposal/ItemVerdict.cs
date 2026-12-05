namespace Foundry.Domain.Proposal;

/// <summary>A verdict on one item of a proposal, before it is stamped (E1.13).</summary>
internal sealed record ItemVerdict(ReviewItemKey Key, Verdict Verdict);
