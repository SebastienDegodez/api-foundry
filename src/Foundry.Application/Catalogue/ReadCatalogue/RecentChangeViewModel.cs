using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// A line of the « Changements récents » panel of the catalogue (FR-301, NFR-03): the API, the version in force and the
/// version proposed, how many of its changes are breaking, and when it was compared (« acme-payments v2.4.1 → v3.0.0 · 1
/// cassant · 2026-12-09 »), and what it changes in one sentence (EP-001-S21, Q1): its first breaking change as
/// <c>diff.classifier v1</c> ordered them, otherwise its first change, none when it found none, and how many other changes
/// it found (« et 2 autres changements »). No AI: the page writes the change with the words of the « Changements » page.
/// </summary>
public sealed record RecentChangeViewModel(ApiName Api, string CurrentVersion, string ProposedVersion, int Breaking, DateTimeOffset ComparedAt)
{
    /// <summary>The change that says what the version proposed changes; none when the comparison found no change.</summary>
    public ApiChangeViewModel? Headline { get; init; }

    /// <summary>How many changes it found besides the one it says.</summary>
    public int OtherChanges { get; init; }

    public static RecentChangeViewModel Of(VersionComparison comparison)
    {
        var (versions, _) = comparison.Outcome.Basis;
        var headline = comparison.Headline();
        return new(comparison.Api(), versions.Current.Value, versions.Proposed.Value, comparison.Outcome.Findings.Operations.Breaking(), comparison.ComparedAt())
        {
            Headline = headline is null ? null : ApiChangeViewModel.Of(headline.Change),
            OtherChanges = Math.Max(comparison.ChangeCount() - 1, 0),
        };
    }
}
