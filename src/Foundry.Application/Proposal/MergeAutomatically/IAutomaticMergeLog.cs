namespace Foundry.Application.Proposal;

/// <summary>
/// Port: where the team's rule of automatic merge says what it could not do and leaves to the next retry (the Java
/// <c>System.Logger</c> of <c>MergeAutomaticallyHandler</c>). It names the proposal and the failure's message, worded by
/// <see cref="AutomaticMergeLogTexts"/>.
/// </summary>
public interface IAutomaticMergeLog
{
    /// <summary>The attempt failed unexpectedly: the merge awaits the next retry.</summary>
    void AwaitsNextRetry(string proposalId, string? failure);
}
