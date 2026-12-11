namespace Foundry.Domain.Design;

/// <summary>What one call was read on (E2.9, FR-103): the scopes it could be judged on, and the declared body fields it carries.</summary>
internal sealed class ReadPlaces
{
    private readonly HashSet<string> judged = [];
    private readonly HashSet<DivergencePlace> present = [];

    internal void Judge(string scope) => judged.Add(scope);

    internal void Present(DivergencePlace field) => present.Add(field);

    /// <summary>These places and those of a part of the same call.</summary>
    internal void Keep(ReadPlaces other)
    {
        judged.UnionWith(other.judged);
        present.UnionWith(other.present);
    }

    internal IReadOnlySet<string> Judged() => judged.ToHashSet();

    internal IReadOnlySet<DivergencePlace> Present() => present.ToHashSet();
}
