namespace Foundry.Application.Proposal;

/// <summary>Refusal to close a pull request already merged: what it changed is taken back by another one.</summary>
public sealed class PullRequestMergedException(Uri address) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "PullRequestMerged";

    public Uri Address { get; } = address;
}
