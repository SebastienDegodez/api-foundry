using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Port: the folders of the guides, read in the repositories bound to the teams, on their forge; nothing is written there.</summary>
public interface IGuideFoldersGateway
{
    /// <summary>The folder of each API whose contract comes from a repository bound to a team; refused with <see cref="CatalogueMicrocksUnavailableException"/> when Microcks does not answer.</summary>
    Task<IReadOnlyDictionary<ApiIdentity, RepositoryFolder>> FoldersAsync(CancellationToken cancellationToken);

    /// <summary>The files of this folder, whatever they are; none when there is no such folder. Refused with <see cref="CatalogueRepositoryUnavailableException"/> when the forge does not answer.</summary>
    Task<IReadOnlyList<RepositoryFile>> FilesInAsync(RepositoryFolder folder, CancellationToken cancellationToken);

    /// <summary>The text of this file; none when it is no longer there. Refused as <see cref="FilesInAsync"/>.</summary>
    Task<RepositoryText?> TextOfAsync(RepositoryFolder folder, RepositoryFile file, CancellationToken cancellationToken);
}
