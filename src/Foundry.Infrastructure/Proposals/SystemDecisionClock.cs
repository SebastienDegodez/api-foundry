using Foundry.Application.Proposal;

namespace Foundry.Infrastructure.Proposals;

/// <summary>The time of a decision, from the host's clock.</summary>
public sealed class SystemDecisionClock(TimeProvider time) : IDecisionClock
{
    public DateTimeOffset Now() => time.GetUtcNow();
}
