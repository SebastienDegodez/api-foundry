namespace Foundry.Domain.Design;

/// <summary>The paths a team space observed, one per call, in arrival order (E2.8).</summary>
public sealed class ObservedPaths
{
    private readonly IReadOnlyList<ObservedPath> paths;

    public ObservedPaths(IEnumerable<ObservedPath> paths)
    {
        this.paths = [.. paths];
    }

    /// <summary>
    /// The paths grouped by the pattern <c>path.naming v2</c> proposes for them once the decisions apply, in the order the
    /// first path of each arrived (E2.8, E2.12).
    /// </summary>
    public IReadOnlyList<PathPatternGroup> Grouped(PathNamingV2 naming, PathDecisions decisions)
    {
        var proposals = naming.Proposals(this);
        return
        [
            .. paths
                .Select(path => new DecidedPath(decisions.Decide(proposals(path), path), path))
                .GroupBy(decided => decided.Pattern.Pattern.Text())
                .Select(Group),
        ];
    }

    /// <summary>
    /// The decided pattern of each of these paths: the pattern <c>path.naming v2</c> proposes for it once the decisions
    /// apply, each distinct path decided once (E2.8, E2.12).
    /// </summary>
    public Func<ObservedPath, DecidedPattern> Decided(PathNamingV2 naming, PathDecisions decisions)
    {
        var proposals = naming.Proposals(this);
        Dictionary<ObservedPath, DecidedPattern> decided = [];
        return path => decided.TryGetValue(path, out var known) ? known : decided[path] = decisions.Decide(proposals(path), path);
    }

    private static PathPatternGroup Group(IEnumerable<DecidedPath> decided)
    {
        var all = decided.ToList();
        return new PathPatternGroup(all[0].Pattern, new ObservedPaths(all.Select(one => one.Path)));
    }

    internal int Count() => paths.Count;

    internal IEnumerable<ObservedPath> Stream() => paths;

    /// <summary>One observed path and the pattern it takes.</summary>
    private sealed record DecidedPath(DecidedPattern Pattern, ObservedPath Path);
}
