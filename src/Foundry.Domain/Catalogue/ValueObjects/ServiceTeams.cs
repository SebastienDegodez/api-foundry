namespace Foundry.Domain.Catalogue;

/// <summary>The team spaces that declare each service (FR-303, Q1), first-class collection.</summary>
public sealed class ServiceTeams
{
    private readonly IReadOnlyList<ServiceDeclaration> declarations;

    private ServiceTeams(IEnumerable<ServiceDeclaration> declarations)
    {
        this.declarations = [.. declarations];
    }

    public static ServiceTeams None { get; } = new([]);

    public static ServiceTeams Of(IEnumerable<ServiceDeclaration> declarations) => new(declarations);
}
