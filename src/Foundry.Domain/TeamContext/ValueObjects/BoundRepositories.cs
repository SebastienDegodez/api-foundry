using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.TeamContext;

/// <summary>The repositories an administrator bound to one team space (E1.1): the only ones its audit may read.</summary>
public sealed class BoundRepositories
{
    private readonly ValueList<RepositoryScope> scopes;

    public BoundRepositories(IEnumerable<RepositoryScope> scopes)
    {
        this.scopes = new ValueList<RepositoryScope>(scopes);
    }

    public static BoundRepositories None() => new([]);

    /// <summary>The scopes of the bindings, in the order they were bound.</summary>
    public IReadOnlyList<RepositoryScope> Scopes() => scopes;

    public bool Covers(RepositoryName repository) => scopes.Any(scope => scope.Covers(repository));

    /// <summary>Refuses a repository no binding covers.</summary>
    public void RequireCovers(RepositoryName repository)
    {
        if (!Covers(repository))
        {
            throw new RepositoryNotReachedException(repository);
        }
    }
}
