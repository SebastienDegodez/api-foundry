using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>The team spaces that declare each service (FR-303, Q1), first-class collection: two team spaces may declare one name.</summary>
public sealed class ServiceTeams
{
    private readonly IReadOnlyList<ServiceDeclaration> declarations;

    private ServiceTeams(IEnumerable<ServiceDeclaration> declarations)
    {
        this.declarations = [.. declarations];
    }

    public static ServiceTeams None { get; } = new([]);

    public static ServiceTeams Of(IEnumerable<ServiceDeclaration> declarations) => new(declarations);

    /// <summary>The team spaces that declare this service, each once; none when no team declares it.</summary>
    public IReadOnlyList<TeamSpaceId> TeamsDeclaring(ServiceName service) =>
        [.. declarations.Where(declaration => declaration.Service == service).Select(declaration => declaration.Team).Distinct()];
}
