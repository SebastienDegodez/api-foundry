namespace Foundry.Domain.SharedKernel;

/// <summary>
/// The files of a repository that hold its contracts, as a glob (<c>**</c><c>/openapi.{yaml,json}</c>) (E5.6). Shared
/// kernel: Team context records it at the first launch, Test design finds the contract files with it. Refused with
/// <see cref="ContractFilePatternInvalidException"/> when blank, longer than <see cref="MaximumLength"/> characters, holding more
/// than <see cref="MaximumWildcards"/> wildcards (<c>* ? [ {</c>), standing for more than
/// <see cref="MaximumAlternatives"/> globs once its groups are expanded, or not a glob. Compiled once, into globs
/// matched without backtracking, so a pattern costs at most the length of a path times its own length (§11 Innocuité).
/// A leading <c>**</c><c>/</c> also matches the repository's root folder.
/// </summary>
public sealed class ContractFilePattern : IEquatable<ContractFilePattern>
{
    internal const int MaximumLength = 200;
    internal const int MaximumWildcards = 8;
    internal const int MaximumAlternatives = 16;
    internal const int MaximumPathLength = 1024;

    private readonly IReadOnlyList<FileGlob> globs;

    public ContractFilePattern(string? value)
    {
        Value = IsAcceptable(value) ? value! : throw new ContractFilePatternInvalidException(value ?? "null");
        globs = Globs(Value);
    }

    /// <summary>The pattern as written.</summary>
    public string Value { get; }

    /// <summary>
    /// Whether this repository path (<c>orders/openapi.yaml</c>) is one of the contract files; a path longer than
    /// <see cref="MaximumPathLength"/> characters never is.
    /// </summary>
    public bool Matches(string path) =>
        path.Length <= MaximumPathLength && globs.Any(glob => glob.Matches(path) || glob.Matches("/" + path));

    public bool Equals(ContractFilePattern? other) => other is not null && other.Value == Value;

    public override bool Equals(object? obj) => Equals(obj as ContractFilePattern);

    public override int GetHashCode() => Value.GetHashCode(StringComparison.Ordinal);

    public override string ToString() => Value;

    private static bool IsAcceptable(string? value) =>
        !string.IsNullOrWhiteSpace(value) && value.Length <= MaximumLength && Wildcards(value) <= MaximumWildcards;

    private static int Wildcards(string pattern) => pattern.Count(character => "*?[{".Contains(character));

    private static IReadOnlyList<FileGlob> Globs(string pattern)
    {
        try
        {
            return FileGlob.Of(pattern, MaximumAlternatives);
        }
        catch (ArgumentException)
        {
            throw new ContractFilePatternInvalidException(pattern);
        }
    }
}
