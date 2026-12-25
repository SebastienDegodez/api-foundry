using Foundry.Application.Proposal;
using Foundry.Application.Shared;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Infrastructure.Proposal;

/// <summary>Adapter of <see cref="IOpenTeamFolderSources"/>: forwards each read to its own source, decides nothing.</summary>
internal sealed class OpenTeamFolderSources(
    IProposalRepositoryReads reads,
    IRepositoryOwners owners,
    IPullRequestLanguagesGateway languages,
    IUserAuthorization user) : IOpenTeamFolderSources
{
    public IUserAuthorization User() => user;

    public ValueTask<AllowedRepositories> SettingsOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        reads.SettingsOfAsync(teamSpaceId, cancellationToken);

    public ValueTask<BoundRepositories> BoundToAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => reads.BoundToAsync(teamSpaceId, cancellationToken);

    public ValueTask<ApiOwner> OwnerOfAsync(RepositoryName repository, CancellationToken cancellationToken) =>
        owners.OwnerOfAsync(repository, cancellationToken);

    public ValueTask<Language> LanguageOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        languages.OfAsync(teamSpaceId, cancellationToken);
}
