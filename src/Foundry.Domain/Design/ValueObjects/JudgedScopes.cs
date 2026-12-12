namespace Foundry.Domain.Design;

/// <summary>The scopes one call could be judged on (E2.9): its status or an object of a side's body.</summary>
internal sealed class JudgedScopes
{
    private readonly HashSet<string> judged = [];

    internal void Judge(string scope) => judged.Add(scope);

    /// <summary>These scopes and those of a part of the same call.</summary>
    internal void Keep(JudgedScopes other) => judged.UnionWith(other.judged);

    internal IReadOnlySet<string> Judged() => judged.ToHashSet();
}
