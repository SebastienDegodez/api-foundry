using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Read model of <see cref="ListPathPatternsUseCase"/>: the path patterns of a team space, in the order the first call of
/// each arrived, at most <see cref="Shown"/>, and how many more were not listed; the algorithm that named
/// them; the contract sources that did not answer, so their contracts did not name this time; the team space's path
/// decisions, most recent first (E2.8, E2.12).
/// </summary>
public sealed record PathPatternListViewModel(
    AlgorithmReference Algorithm,
    ValueList<ObservedPathPattern> Patterns,
    int Hidden,
    ValueList<string> Unreached,
    ValueList<PathPatternDecided> Decisions)
{
    /// <summary>The patterns listed at most; the others are counted, not listed.</summary>
    public const int Shown = 500;

    private const int ObservedShown = 3;

    /// <summary>The pattern written so, among those of the team space now.</summary>
    public ObservedPathPattern? Find(string text) => Patterns.FirstOrDefault(observed => observed.Pattern.Text() == text);

    /// <summary>The listing of a catalog: its groups in order, the first <see cref="Shown"/> listed and the others counted.</summary>
    public static PathPatternListViewModel Of(
        PathPatternCatalog catalog, IReadOnlyList<string> unreached, IReadOnlyList<PathPatternDecided> decided)
    {
        var groups = catalog.Grouped();
        return new PathPatternListViewModel(
            PathNamingV2.Reference,
            [.. groups.Take(Shown).Select(group => new ObservedPathPattern(
                group.Decided.Pattern, group.Decided.Status, group.Calls(), [.. group.Observed(ObservedShown)]))],
            Math.Max(0, groups.Count - Shown),
            [.. unreached],
            [.. decided.Reverse()]);
    }
}

/// <summary>
/// One pattern of a team space's traffic: the pattern with its parameters and their origins, its status, how many calls it
/// holds and the first paths it holds, at most three (E2.8, E2.12).
/// </summary>
public sealed record ObservedPathPattern(PathPattern Pattern, PatternStatus Status, int Calls, ValueList<string> Observed);
