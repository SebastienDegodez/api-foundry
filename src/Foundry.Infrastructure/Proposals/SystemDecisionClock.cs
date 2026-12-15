using Foundry.Application.Proposal;

namespace Foundry.Infrastructure.Proposals;

/// <summary>The time of a decision, from the host's clock.</summary>
internal sealed class SystemDecisionClock(TimeProvider time) : IDecisionClock
{
    public DateTimeOffset Now() => time.GetUtcNow();
}
