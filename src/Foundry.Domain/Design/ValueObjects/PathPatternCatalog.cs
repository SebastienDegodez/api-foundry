namespace Foundry.Domain.Design;

/// <summary>
/// The path patterns of a team space (E2.8, E2.12): each observed path named by <c>path.naming v2</c> after the templates of
/// its contracts and its dictionaries, then the decisions of its journal applied. Built from plain data, the callers read
/// the ports and pass what they read; the catalog reads nothing and decides from what it was given.
/// </summary>
public sealed class PathPatternCatalog
{
    private readonly ObservedPaths paths;
    private readonly Judgement judgement;

    public PathPatternCatalog(
        IEnumerable<RestContract> contracts,
        IEnumerable<ObservedPath> observed,
        IEnumerable<NamingDictionaryFile> dictionaries,
        IEnumerable<PathPatternDecided> decided)
    {
        paths = new ObservedPaths(observed);
        judgement = new Judgement(
            new PathNamingV2(ContractPathTemplates.Of(contracts), new NamingDictionaries(dictionaries)),
            new PathDecisions(decided.Select(one => one.Decision)));
    }

    /// <summary>The paths grouped by the pattern each takes once the decisions apply, in the order the first path of each arrived.</summary>
    public IReadOnlyList<PathPatternGroup> Grouped() => paths.Grouped(judgement.Naming, judgement.Decisions);

    /// <summary>The decided pattern of each path, each distinct path decided once.</summary>
    public Func<ObservedPath, DecidedPattern> Decided() => paths.Decided(judgement.Naming, judgement.Decisions);

    /// <summary>What the paths are named by and the decisions applied to them.</summary>
    private sealed record Judgement(PathNamingV2 Naming, PathDecisions Decisions);
}
