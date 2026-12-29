using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Port: the cards of the agents, read beside the contracts in the repositories bound to the teams, on their forge; nothing is written there.</summary>
public interface IAgentCardFilesGateway
{
    /// <summary>The places beside each contract an API is imported from, in a repository bound to a team, the first being the one its card is read in; refused with <see cref="CatalogueMicrocksUnavailableException"/> when Microcks does not answer.</summary>
    Task<ILookup<ApiIdentity, AgentCardPlace>> PlacesAsync(CancellationToken cancellationToken);

    /// <summary>The files of this folder, whatever they are; none when there is no such folder. Refused with <see cref="CatalogueRepositoryUnavailableException"/> when the forge does not answer.</summary>
    Task<IReadOnlyList<RepositoryFile>> FilesInAsync(RepositoryFolder folder, CancellationToken cancellationToken);

    /// <summary>The text of this file; none when it is no longer there. Refused as <see cref="FilesInAsync"/>.</summary>
    Task<RepositoryText?> TextOfAsync(RepositoryFolder folder, RepositoryFile file, CancellationToken cancellationToken);
}
