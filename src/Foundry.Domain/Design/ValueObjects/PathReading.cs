namespace Foundry.Domain.Design;

/// <summary>
/// How a measure reads the paths of a team space: the decisions of its people, a path kept fixed matching only an exact
/// template (E2.12), and the pattern each path takes in the Sources screen (E2.8).
/// </summary>
public sealed record PathReading(PathDecisions Decisions, Func<ObservedPath, DecidedPattern> Patterns);
