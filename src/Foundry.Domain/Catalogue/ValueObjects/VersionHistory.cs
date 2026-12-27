using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// What Foundry knows of the past of an API (FR-301): its versions that were in force, and the comparisons it keeps of them,
/// those a more recent one replaced included.
/// </summary>
public sealed record VersionHistory(KnownVersions Versions, VersionComparisons Comparisons)
{
    /// <summary>What came into force since this version, one of <see cref="Versions"/>.</summary>
    public ChangesSince Since(ApiVersion version) => new(version, this);

    /// <summary>
    /// What Foundry told of the change that brought the version in force, from the version before it: told when the comparisons kept lead
    /// from one to the other. The oldest ones replaced are not kept for ever, nor were those without a breaking change by a former version of
    /// Foundry: once the version in force is itself compared, nobody can tell any more.
    /// </summary>
    internal LastChange LastChange()
    {
        if (Versions.BeforeInForce() is not { } before)
        {
            return Catalogue.LastChange.None;
        }

        var forgotten = Comparisons.Any(comparison => comparison.Versions().Current == Versions.InForce) ? Catalogue.LastChange.Forgotten : Catalogue.LastChange.NotTold;
        return Since(before).IsWhole() ? Catalogue.LastChange.Told : forgotten;
    }

    /// <summary>
    /// The comparisons of a version that is not in force yet, proposed or already merged, the most recent first; never the fix of a
    /// version older than the one it was compared with, which nobody migrates to.
    /// </summary>
    internal IEnumerable<VersionComparison> Ahead() =>
        Comparisons.Where(comparison => !comparison.Versions().GoBack() && !(comparison.IsMerged() && Versions.Hold(comparison.Versions().Proposed)));
}

/// <summary>What Foundry told of the change that brought the version of an API in force.</summary>
public enum LastChange
{
    /// <summary>Foundry knows no version before the one in force: there is no change to tell.</summary>
    None,

    /// <summary>Foundry compared the two versions.</summary>
    Told,

    /// <summary>Foundry never compared them.</summary>
    NotTold,

    /// <summary>A more recent comparison may have replaced theirs.</summary>
    Forgotten,
}

/// <summary>
/// What came into force in an API since a version (FR-301): the comparisons Foundry keeps from that version on, whether they lead
/// without a gap to the version in force, and the versions not in force yet, which changed nothing so far.
/// </summary>
public sealed record ChangesSince(ApiVersion Version, VersionHistory History)
{
    /// <summary>The version in force, the one the changes lead to.</summary>
    public ApiVersion InForce => History.Versions.InForce;

    /// <summary>
    /// The comparisons from this version to the one in force, the oldest merge first: the order in which a consumer migrates. A pull
    /// request merged without a new version number is one of them, even from the version in force.
    /// </summary>
    public IReadOnlyList<VersionComparison> Steps() =>
        [.. History.Comparisons.Merged().Where(step => History.Versions.GoThrough(step.Versions(), Version))];

    /// <summary>
    /// Whether each step starts where another one led, from this version to the one in force: otherwise Foundry never compared a
    /// version between them, or no longer keeps its comparison, and changes may be missing.
    /// </summary>
    public bool IsWhole() => Reached().Contains(InForce);

    /// <summary>Whether the version in force went back before this one: nothing came into force since, and what changed is not compared.</summary>
    public bool HasGoneBack() => History.Versions.WentBackFrom(Version);

    /// <summary>The comparisons of the versions not in force yet, the most recent first.</summary>
    public IReadOnlyList<VersionComparison> Ahead() => [.. History.Ahead()];

    private HashSet<ApiVersion> Reached()
    {
        HashSet<ApiVersion> reached = [Version];
        foreach (var versions in Steps().Select(step => step.Versions()).Where(versions => reached.Contains(versions.Current)))
        {
            reached.Add(versions.Proposed);
        }

        return reached;
    }
}
