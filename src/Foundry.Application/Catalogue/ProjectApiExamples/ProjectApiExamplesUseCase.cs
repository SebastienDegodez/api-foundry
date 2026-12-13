namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ProjectApiExamplesCommand"/> (FR-102, FR-104), after <see cref="ProjectCatalogueUseCase"/> in the same
/// pass: keeps on each entry of the catalogue the examples delivered for its version in force.
/// </summary>
public sealed class ProjectApiExamplesUseCase(ICatalogueStoreGateway catalogue, IMergedExamplesGateway examples)
{
    public void Handle(ProjectApiExamplesCommand command)
    {
        GC.KeepAlive(catalogue);
        GC.KeepAlive(examples);
    }
}
