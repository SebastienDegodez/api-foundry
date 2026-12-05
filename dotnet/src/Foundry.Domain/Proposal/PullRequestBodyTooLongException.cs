namespace Foundry.Domain.Proposal;

/// <summary>Refusal of a pull request body over GitHub's limit.</summary>
public sealed class PullRequestBodyTooLongException(int limit) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "PullRequestBodyTooLong";

    public int Limit { get; } = limit;
}
