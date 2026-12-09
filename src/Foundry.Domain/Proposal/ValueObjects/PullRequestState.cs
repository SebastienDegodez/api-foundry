namespace Foundry.Domain.Proposal;

/// <summary>
/// Where a pull request that delivers examples stands in the delivered examples journal (FR-104): opened, merged, or
/// closed without a merge. An example counts as delivered only once its pull request is merged; one closed without a merge
/// stays in the journal and is never delivered.
/// </summary>
public enum PullRequestState
{
    Opened,
    Merged,
    Closed,
}

/// <summary>What a <see cref="PullRequestState"/> tells.</summary>
public static class PullRequestStates
{
    /// <summary>Whether the examples of a pull request in this state are delivered: only once it is merged.</summary>
    public static bool Delivers(this PullRequestState state) => state == PullRequestState.Merged;

    /// <summary>The kebab-case code of the state: <c>opened</c>, <c>merged</c>, <c>closed</c>.</summary>
    public static string Text(this PullRequestState state) => EnumCodes.Kebab(state.ToString());

    /// <summary>The state of this code; <see cref="ArgumentOutOfRangeException"/> for a code no state writes.</summary>
    public static PullRequestState WithText(string text)
    {
        // Stryker disable once String : exception message (Sebastien, 2026-12-06)
        return Enum.GetValues<PullRequestState>().Cast<PullRequestState?>().FirstOrDefault(state => state!.Value.Text() == text)
            ?? throw new ArgumentOutOfRangeException(nameof(text), text, "not a pull request state");
    }
}
