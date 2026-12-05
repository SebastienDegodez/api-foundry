namespace Foundry.Domain.Proposal;

/// <summary>Refusal of a pull request title over GitHub's limit or on several lines.</summary>
public sealed class PullRequestTitleInvalidException(int limit) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "PullRequestTitleInvalid";

    public int Limit { get; } = limit;
}
