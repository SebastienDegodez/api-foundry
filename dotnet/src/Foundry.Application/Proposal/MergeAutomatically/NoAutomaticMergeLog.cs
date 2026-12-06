namespace Foundry.Application.Proposal;

/// <summary>The automatic merge log of an instance that keeps none.</summary>
internal sealed class NoAutomaticMergeLog : IAutomaticMergeLog
{
    public void AwaitsNextRetry(string proposalId, string? failure)
    {
    }
}
