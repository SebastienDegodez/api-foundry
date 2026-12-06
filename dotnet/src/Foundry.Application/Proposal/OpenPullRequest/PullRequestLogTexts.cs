namespace Foundry.Application.Proposal;

/// <summary>
/// The warnings of the opening of a pull request, worded exactly as the Java <c>OpenPullRequestHandler</c> and
/// <c>PullRequestTrace</c> log lines were, every value made <see cref="Printable"/>.
/// </summary>
public static class PullRequestLogTexts
{
    /// <summary>The team's rule of automatic merge could not take the pull request opened.</summary>
    public static string AutomaticMergeNotTaken(string proposalId, string? failure)
    {
        return "The pull request of proposal " + Printable.Of(proposalId)
            + " opened; the team's rule of automatic merge could not take it: " + Printable.Of(failure);
    }

    /// <summary>The journal could not keep the pull request opened.</summary>
    public static string JournalNotKept(string proposalId, string? failure)
    {
        // Stryker disable once String : operator log text, not mutated (Sebastien, 2026-12-06)
        return "The pull request of proposal " + Printable.Of(proposalId) + " opened; the journal could not keep it: "
            + Printable.Of(failure);
    }
}
