using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;

namespace Foundry.Infrastructure.Forges;

/// <summary>
/// What the guides of the APIs ask of one forge: the files of a folder, and the text of one with the date of the last commit that changed it, read with
/// the rights Foundry has there already. <see cref="CatalogueRepositoryUnavailableException"/> when the forge does not answer, or does not let Foundry read.
/// </summary>
internal interface IGuideForge
{
    /// <summary>The files of the folder, none of its folders; none when the forge finds no such folder.</summary>
    Task<IReadOnlyList<GuideFile>> FilesInAsync(GuideFolder folder, CancellationToken cancellationToken);

    /// <summary>The text of the file as listed, cut when it is longer than a guide may be; none when it is no longer there.</summary>
    Task<GuideText?> TextOfAsync(GuideFolder folder, GuideFile file, CancellationToken cancellationToken);
}
