using Foundry.Application.Shared;

namespace Foundry.Application.Proposal;

/// <summary>
/// The warnings of the opening of a pull request, every value made <see cref="Printable"/>.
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
    // Stryker disable once all : operator log text, not mutated (Sebastien, 2026-12-06)
    public static string JournalNotKept(string proposalId, string? failure)
    {
        return "The pull request of proposal " + Printable.Of(proposalId) + " opened; the journal could not keep it: "
            + Printable.Of(failure);
    }

    /// <summary>The delivered examples journal could not keep the examples of the pull request opened.</summary>
    // Stryker disable once all : operator log text, not mutated (Sebastien, 2026-12-06)
    public static string DeliveredExamplesNotKept(string proposalId, string? failure)
    {
        return "The pull request of proposal " + Printable.Of(proposalId)
            + " opened; the delivered examples journal could not keep its examples: " + Printable.Of(failure);
    }

    /// <summary>The forge did not pin the pull request opened.</summary>
    // Stryker disable once all : operator log text, not mutated (Sebastien, 2026-12-06)
    public static string DeliveredExamplesNotPinned(string proposalId)
    {
        return "The pull request of proposal " + Printable.Of(proposalId)
            + " opened without a number: its examples are not kept in the delivered examples journal";
    }
}
