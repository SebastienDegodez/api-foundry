using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The « Changements » page of an API at the « Portail partenaires » (FR-609, FR-607): its name, and the breaking changes each
/// new version brings whose migration guide is published; nothing of a team, a consumer, a pull request or the traffic.
/// </summary>
public sealed record PartnerChangesViewModel(string Api, IReadOnlyList<PartnerVersionChangesViewModel> Versions);

/// <summary>
/// The changes one version brings to the version in force, whether that version is only proposed, its pull request not merged,
/// and the date until which the version in force stays served; none while none is announced (FR-305).
/// </summary>
public sealed record PartnerVersionChangesViewModel(string CurrentVersion, string ProposedVersion, bool Proposed, DateOnly? ServedUntil, IReadOnlyList<PartnerChangeViewModel> Changes)
{
    public static PartnerVersionChangesViewModel Of(PartnerVersionChanges version)
    {
        var ((current, next), (servedUntil, proposed)) = version.Release;
        return new(current.Value, next.Value, proposed, servedUntil, [.. version.Changes.Select(PartnerChangeViewModel.Of)]);
    }
}

/// <summary>A breaking change of an operation, as <c>diff.classifier v1</c> gives it, and its guide.</summary>
public sealed record PartnerChangeViewModel(string Operation, ApiChangeViewModel Change, PartnerGuideViewModel Guide)
{
    public static PartnerChangeViewModel Of(PartnerChange change) =>
        new(change.Change.Operation.Shown(), ApiChangeViewModel.Of(change.Change.Operation, change.Change.Change), PartnerGuideViewModel.Of(change.Guide));
}

/// <summary>
/// The guide as a partner reads it: « relu par l'équipe propriétaire le 2026-12-15 », its explanation, and its calls before
/// and after; none where the guide holds none, or none a partner may read.
/// </summary>
public sealed record PartnerGuideViewModel(DateOnly ReviewedOn, string? Explanation, string? Before, string? After)
{
    public static PartnerGuideViewModel Of(PartnerGuide guide) => new(guide.ReviewedOn, guide.Text.Explanation, guide.Text.Code?.Before, guide.Text.Code?.After);
}
