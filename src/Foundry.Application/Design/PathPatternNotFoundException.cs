namespace Foundry.Application.Design;

/// <summary>Refusal of a decision on a pattern that is not one of the team space's path patterns now (E2.12). Names the pattern.</summary>
public sealed class PathPatternNotFoundException(string pattern) : Exception(Reason)
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "PathPatternNotFound";

    public string Pattern { get; } = pattern;
}
