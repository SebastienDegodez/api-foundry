namespace Foundry.Application.Proposal;

/// <summary>
/// The warnings of the team's rule of automatic merge, worded exactly as the Java <c>MergeAutomaticallyHandler</c> log
/// line was, every value made <see cref="Printable"/>.
/// </summary>
public static class AutomaticMergeLogTexts
{
    /// <summary>The attempt failed unexpectedly: the merge awaits the next retry.</summary>
    public static string AwaitsNextRetry(string proposalId, string? failure)
    {
        // Stryker disable once String : operator log text, not mutated (Sebastien, 2026-12-06)
        return "The automatic merge of proposal " + Printable.Of(proposalId) + " awaits the next retry: "
            + Printable.Of(failure);
    }
}
