namespace Foundry.Application.Proposal;

/// <summary>The follow-up log of an instance that keeps none.</summary>
internal sealed class NoPullRequestFollowUpLog : IPullRequestFollowUpLog
{
    public void NotFollowed(string teamSpaceId, string pullRequest, string failure)
    {
    }
}
