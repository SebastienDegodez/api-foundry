using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Xunit;

namespace Foundry.UnitTest.Design;

/// <summary>The bound of the path decisions a team space keeps (E2.12): the domain refuses the one after the limit.</summary>
public sealed class PathDecisionsBoundTests
{
    private static readonly IPathDecision Decision = new PathConfirmation(PathPattern.Parse("/payments/{id}", NamingOrigin.Person()));

    private static PathDecisionStamp Stamp() => new(new Decider("alice"), DateTimeOffset.UnixEpoch);

    [Fact]
    public void TheLastDecisionUnderTheLimitIsKept()
    {
        var kept = PathDecisions.Kept(PathDecisions.Limit - 1, Decision, Stamp());

        Assert.Same(Decision, kept.Decision);
    }

    [Fact]
    public void TheDecisionAfterTheLimitIsRefusedWithTheLimit()
    {
        var refusal = Assert.Throws<PathDecisionsFullException>(() => PathDecisions.Kept(PathDecisions.Limit, Decision, Stamp()));

        Assert.Equal(PathDecisions.Limit, refusal.Limit);
    }
}
