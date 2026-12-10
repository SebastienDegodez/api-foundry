using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;

namespace Foundry.Infrastructure.Catalogue;

#pragma warning disable CS9113 // Skeleton of DISTILL: DELIVER keeps the document in the directory.
/// <summary>
/// The catalogue kept as files in the directory shared by the replicas (<c>foundry.decisions.directory</c>), under
/// <c>.catalogue/</c>. Skeleton of DISTILL: it keeps nothing yet.
/// </summary>
public sealed class FileCatalogueStore(string directory) : ICatalogueStoreGateway
#pragma warning restore CS9113
{
    public void Write(InternalCatalogue catalogue)
    {
    }

    public InternalCatalogue? Read() => null;
}
