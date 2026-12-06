namespace Foundry.Infrastructure.GitHub;

/// <summary>
/// GitHub did not answer within the timeout, or answered what Foundry cannot read; each gateway turns it into its own
/// refusal.
/// </summary>
internal sealed class GitHubUnreachableException : Exception
{
    public GitHubUnreachableException(string reason)
        : base(reason)
    {
    }

    public GitHubUnreachableException(Exception cause)
        : base(cause.GetType().Name, cause)
    {
    }
}
