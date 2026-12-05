namespace Foundry.Domain.Proposal;

/// <summary>Refusal of a pull request description without title (E1.10).</summary>
public sealed class PullRequestTitleMissingException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "PullRequestTitleMissing";
}
