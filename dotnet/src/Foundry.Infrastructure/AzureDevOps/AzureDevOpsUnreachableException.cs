namespace Foundry.Infrastructure.AzureDevOps;

/// <summary>
/// Azure DevOps did not answer within the timeout, answered what Foundry cannot read, or Foundry's token file can no
/// longer be read; each gateway turns it into its own refusal. Never carries the token.
/// </summary>
internal sealed class AzureDevOpsUnreachableException : Exception
{
    public AzureDevOpsUnreachableException(string reason)
        : base(reason)
    {
    }

    public AzureDevOpsUnreachableException(Exception cause)
        : base(cause.GetType().Name, cause)
    {
    }
}
