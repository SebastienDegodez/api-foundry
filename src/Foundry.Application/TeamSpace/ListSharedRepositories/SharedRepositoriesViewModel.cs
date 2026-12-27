using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>The repositories a team space shares, by name; none when their journal cannot be read, so that nobody can tell.</summary>
public sealed record SharedRepositoriesViewModel(IReadOnlyList<SharedRepositoryViewModel>? Repositories);

/// <summary>A repository on its forge, and the other team spaces that own it too.</summary>
public sealed record SharedRepositoryViewModel(string Forge, string Repository, IReadOnlyList<string> Spaces)
{
    internal static SharedRepositoryViewModel Of(SharedRepository shared) =>
        new(shared.Repository.Forge.Identifier, shared.Repository.Value, [.. shared.With.Select(space => space.Value)]);
}
