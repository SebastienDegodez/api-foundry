namespace Foundry.Application.Proposal;

/// <summary>Refusal to discard a proposal a pull request was opened from: what is to be taken back is the pull request.</summary>
public sealed class ProposalDeliveredException(string pullRequest) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ProposalDelivered";

    /// <summary>The address of that pull request.</summary>
    public string PullRequest { get; } = pullRequest;
}
