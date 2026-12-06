namespace Foundry.Application.Proposal;

/// <summary>The retention log of an instance that keeps none.</summary>
internal sealed class NoProposalRetentionLog : IProposalRetentionLog
{
    public void NotForgotten(string teamSpaceId, string failure)
    {
    }
}
