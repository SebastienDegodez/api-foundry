using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;

namespace Foundry.Infrastructure.Forges;

/// <summary>
/// What the guides of the APIs and the cards of their agents ask of one forge: the files of a folder, and the text of one with the date of the last commit that changed it, read with
/// the rights Foundry has there already. <see cref="CatalogueRepositoryUnavailableException"/> when the forge does not answer, or does not let Foundry read.
/// </summary>
internal interface IRepositoryFilesForge
{
    /// <summary>The files of the folder, none of its folders; none when the forge finds no such folder.</summary>
    Task<IReadOnlyList<RepositoryFile>> FilesInAsync(RepositoryFolder folder, CancellationToken cancellationToken);

    /// <summary>The text of the file as listed, cut when it is longer than what is kept; none when it is no longer there.</summary>
    Task<RepositoryText?> TextOfAsync(RepositoryFolder folder, RepositoryFile file, CancellationToken cancellationToken);
}
