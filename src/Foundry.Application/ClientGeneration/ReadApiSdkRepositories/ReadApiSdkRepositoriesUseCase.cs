using Foundry.Application.Shared;
using Foundry.Domain.ClientGeneration;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Handles <see cref="ReadApiSdkRepositoriesQuery"/> (EP-007 AC-01, AC-03 to AC-05): the SDK repositories of the API, each with
/// its address on its forge and its state as its forge tells it (<see cref="ISdkRepositoryStatesGateway"/>): « to
/// initialise », « initialising » with the address of the pull request open, « autonomous » on the version of the contract
/// its code was generated from, told against the version in force (<c>AutonomousRepository.FreshnessAgainst</c>): up to date, its
/// regeneration in review with the address of its pull request, or expected; or « unknown » while its forge tells nothing of it, so that the tab is still read and links
/// the repository; none before an administrator gives one. Its initialisation is offered to who may change the team space of its owner alone, in a language the instance offers, while it
/// is to initialise. Read by whoever reads the page of the API, as the catalogue is: an API private to teams of which the
/// caller is none (A5.2) has none, as one that does not exist, so that its repositories never tell it exists. An identity of
/// a partner company is refused (<see cref="IUserAuthorization.RequireInternalUser"/>, FR-603).
/// </summary>
public sealed class ReadApiSdkRepositoriesUseCase(
    ISdkRepositoriesGateway repositories,
    ISdkApiSightingsGateway apis,
    IUserAuthorization authorization,
    ISdkRepositoryStatesGateway states,
    ISdkInitialisationOffer offer)
{
    public async Task<IReadOnlyList<SdkRepositoryViewModel>> HandleAsync(ReadApiSdkRepositoriesQuery query, CancellationToken cancellationToken)
    {
        authorization.RequireInternalUser();
        var teams = authorization.TeamSpaces();
        if (!await apis.SeesAsync(query.Api, teams, cancellationToken))
        {
            return [];
        }

        var owned = await offer.OwnerTeamOfAsync(query.Api, authorization.ChangeableTeamSpaces(), cancellationToken) is not null;
        var inForce = await apis.VersionInForceAsync(query.Api, cancellationToken);
        var views = new List<SdkRepositoryViewModel>();
        foreach (var repository in (await repositories.ReadAsync(cancellationToken)).Of(query.Api))
        {
            var state = await states.StateOfAsync(repository, cancellationToken);
            views.Add(SdkRepositoryViews.Of(repository, state, inForce) with
            {
                Address = states.AddressOf(repository.Repository).AbsoluteUri,
                Initializable = owned && offer.Offered().Offers(repository.Target.Language) && state is AwaitingInitialisation,
            });
        }

        return views;
    }
}
