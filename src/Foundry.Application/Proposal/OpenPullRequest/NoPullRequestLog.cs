namespace Foundry.Application.Proposal;

/// <summary>The pull request log of an instance that keeps none.</summary>
internal sealed class NoPullRequestLog : IPullRequestLog
{
    public void AutomaticMergeNotTaken(string proposalId, string? failure)
    {
    }

    public void JournalNotKept(string proposalId, string? failure)
    {
    }

    public void DeliveredExamplesNotKept(string proposalId, string? failure)
    {
    }

    public void DeliveredExamplesNotPinned(string proposalId)
    {
    }
}
