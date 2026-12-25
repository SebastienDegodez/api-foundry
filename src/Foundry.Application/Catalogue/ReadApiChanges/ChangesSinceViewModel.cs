using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The part of a past a reader asked for (FR-301): the version they use and the one in force, as the contract writes them; whether
/// the comparisons Foundry keeps lead from one to the other without a gap; and the versions that are not in force yet, which
/// are named and whose changes are not given.
/// </summary>
public sealed record ChangesSinceViewModel(string Version, string InForce, bool Whole, IReadOnlyList<VersionComparisonViewModel> Ahead)
{
    /// <summary>Whether the version in force went back before the one they use, which was retired: nothing came into force since.</summary>
    public bool WentBack { get; init; }

    public static ChangesSinceViewModel Of(ChangesSince since)
    {
        ArgumentNullException.ThrowIfNull(since);
        return new(since.Version.Value, since.InForce.Value, since.IsWhole(), [.. since.Ahead().Select(VersionComparisonViewModel.Of)]) { WentBack = since.HasGoneBack() };
    }
}
