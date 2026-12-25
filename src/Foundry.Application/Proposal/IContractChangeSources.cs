using Foundry.Application.Shared;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.Proposal;

/// <summary>
/// Port: the reads a contract change needs to be previewed or opened (E1.9, E1.14, E1.15, E2.10): how the changed contract
/// differs from the one in force, the language of the team space's pull requests, the repositories a reach decision reads
/// and the checks of E1.10. The adapter only forwards each read; the rules stay in the domain and in
/// <see cref="CorrectionPullRequests"/>.
/// </summary>
public interface IContractChangeSources
{
    /// <summary>The rights of the user who corrects or updates the contract.</summary>
    IUserAuthorization User();

    ValueTask<ProposedCompatibility> ClassifyAsync(string current, string proposed, CancellationToken cancellationToken);

    ValueTask<Language> LanguageOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    ValueTask<AllowedRepositories> SettingsOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    ValueTask<BoundRepositories> BoundToAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    ValueTask<CheckReport> CheckAsync(DeliveryCandidate candidate, CancellationToken cancellationToken);
}
