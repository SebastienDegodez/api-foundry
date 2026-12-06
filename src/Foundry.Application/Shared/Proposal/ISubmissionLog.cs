namespace Foundry.Application.Shared.Proposal;

/// <summary>
/// Port: where a submission says that the team's rule of automatic acceptance failed after the proposal was committed
/// (the Java handler wrote a warning to the system logger). It names the proposal, never the content.
/// </summary>
public interface ISubmissionLog
{
    void RuleCouldNotAccept(string proposalId, Exception failure);

    /// <summary>A log that says nothing.</summary>
    static readonly ISubmissionLog Silent = new SilentSubmissionLog();
}

internal sealed class SilentSubmissionLog : ISubmissionLog
{
    public void RuleCouldNotAccept(string proposalId, Exception failure)
    {
    }
}
