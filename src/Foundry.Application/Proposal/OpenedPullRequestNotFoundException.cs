namespace Foundry.Application.Proposal;

/// <summary>
/// Refusal: no journal keeps the opening of a pull request for this subject (a proposal, a contract file), nor does the
/// forge hold one from the branch of a team folder change, so its address cannot be read back (E1.13): none was opened, or
/// the journal could not keep it, which the opening logged.
/// </summary>
public sealed class OpenedPullRequestNotFoundException(string subject) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "OpenedPullRequestNotFound";

    /// <summary>The proposal, the contract or the branch the pull request was looked for.</summary>
    public string Subject { get; } = subject;
}
