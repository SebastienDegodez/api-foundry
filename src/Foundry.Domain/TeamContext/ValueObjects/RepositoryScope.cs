using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.TeamContext;

/// <summary>
/// The repositories an administrator binds to a team space (E1.1): one repository (<c>payments/order-api</c>) or every
/// repository of an owner (<c>payments/*</c>), on a forge. Names compare in lower case.
/// </summary>
public sealed record RepositoryScope
{
    private const string Every = "/*";

    /// <summary>
    /// Refused with <see cref="RepositoryLocationInvalidException"/> unless it names a repository as many segments of git
    /// names as its forge does, or a shorter prefix followed by <c>/*</c>: a binding that could never cover a repository
    /// is refused instead of silently binding nothing.
    /// </summary>
    public RepositoryScope(Forge forge, string? pattern)
    {
        var named = pattern ?? "null";
        Forge = forge;
        Pattern = Normalized(forge, named);
    }

    public Forge Forge { get; }

    public string Pattern { get; }

    /// <summary>Whether the repository is the one this scope names, or one under its owner.</summary>
    public bool Covers(RepositoryName repository) =>
        repository.Forge == Forge && (Named(repository) == Lowered || (Lowered.EndsWith(Every, StringComparison.Ordinal) && Named(repository).StartsWith(Lowered[..^1], StringComparison.Ordinal)));

    /// <summary>The one repository this scope names; none for every repository of an owner.</summary>
    internal RepositoryName? Repository() => Pattern.EndsWith(Every, StringComparison.Ordinal) ? null : new RepositoryName(Forge, Pattern);

    /// <summary>How narrow the scope is: a repository is narrower than every repository of its owner.</summary>
    internal int Narrowness() => Pattern.EndsWith(Every, StringComparison.Ordinal) ? Pattern.Length : int.MaxValue;

    private static string Normalized(Forge forge, string named)
    {
        if (!named.EndsWith(Every, StringComparison.Ordinal))
        {
            return new RepositoryName(forge, named).Value;
        }
        forge.RequirePrefix(named[..^Every.Length]);
        return forge.Normalized(named);
    }

    private static string Named(RepositoryName repository) => repository.Value.ToLowerInvariant();

    private string Lowered => Pattern.ToLowerInvariant();
}
