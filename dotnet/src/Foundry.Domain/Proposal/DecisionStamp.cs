namespace Foundry.Domain.Proposal;

public sealed record DecisionStamp(Reviewer Reviewer, DateTimeOffset DecidedAt);
