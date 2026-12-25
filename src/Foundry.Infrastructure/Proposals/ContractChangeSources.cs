using Foundry.Application.Proposal;
using Foundry.Application.Shared;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Infrastructure.Proposals;

/// <summary>
/// Proposal's <see cref="IContractChangeSources"/>: forwards each read to the compatibility classification, the pull request
/// languages, the team's repositories, the delivery checks and the user's rights. It decides nothing.
/// </summary>
internal sealed class ContractChangeSources(IProposedCompatibility compatibility, IProposalRepositoryReads repositories,
    IPullRequestLanguagesGateway languages, IAsyncDeliveryChecks checks, IUserAuthorization user) : IContractChangeSources
{
    public IUserAuthorization User() => user;

    public ValueTask<ProposedCompatibility> ClassifyAsync(string current, string proposed, CancellationToken cancellationToken) =>
        compatibility.ClassifyAsync(current, proposed, cancellationToken);

    public ValueTask<Language> LanguageOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        languages.OfAsync(teamSpaceId, cancellationToken);

    public ValueTask<AllowedRepositories> SettingsOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        repositories.SettingsOfAsync(teamSpaceId, cancellationToken);

    public ValueTask<BoundRepositories> BoundToAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => repositories.BoundToAsync(teamSpaceId, cancellationToken);

    public ValueTask<CheckReport> CheckAsync(DeliveryCandidate candidate, CancellationToken cancellationToken) =>
        checks.CheckAsync(candidate, cancellationToken);
}
