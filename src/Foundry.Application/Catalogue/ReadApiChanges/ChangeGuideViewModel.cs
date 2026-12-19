using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The migration guide under one breaking change of the « Changements » page (FR-304, NFR-03): published, with the
/// explanation and the calls before and after in C# as the owner team accepted them, the team that reviewed it and the
/// day, « ancien » once that review is older than the staleness threshold of the instance; or not published (still in
/// review, or rejected): « guide de migration non publié », nothing else shown, never presented as verified.
/// </summary>
public sealed record ChangeGuideViewModel(bool Published, string? Explanation, MigrationCallsViewModel? Calls, string? ReviewedBy, DateTimeOffset? ReviewedAt, bool Stale)
{
    /// <summary>The guide of a breaking change no review published: « guide de migration non publié », nothing else.</summary>
    public static ChangeGuideViewModel Unpublished { get; } = new(false, null, null, null, null, false);

    /// <summary>
    /// The guide as the review that published it makes it, seen at <paramref name="now"/>: its explanation and calls as
    /// accepted, its reviewer and day, « ancien » beyond the threshold; not published when no review published it.
    /// </summary>
    public static ChangeGuideViewModel Of(MigrationGuideReview? published, StalenessThreshold threshold, DateTimeOffset now)
    {
        if (published?.Published() is not { } guide)
        {
            return Unpublished;
        }

        var reviewer = published.Reviewer();
        return new(true, guide.Explanation.Text, guide.Calls is null ? null : MigrationCallsViewModel.Of(guide.Calls), reviewer.Team.Value, reviewer.At, reviewer.IsStaleUnder(threshold, now));
    }
}
