using Foundry.Application.Shared;
using Foundry.Domain.ClientGeneration;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Handles <see cref="InitialiseSdkRepositoryCommand"/> (PRD of the portal P4.10, EP-007 AC-01, AC-03 to AC-05): a member of
/// the owner team of the API alone initialises its SDK repository (<see cref="SdkInitialisationReservedToOwnerTeamException"/>,
/// whatever the API, so that the refusal tells nothing of it), never an agent of theirs (<see cref="IUserAuthorization.RequireReviewer"/>, A6.8); the repository must have been given to Foundry
/// (<see cref="SdkRepositoryNotGivenException"/>). Its forge decides next (<c>SdkRepositoryState.ShouldOpenInitialisation</c>): a
/// pull request of its initialisation still open is never opened again, an autonomous repository is refused, and so is one
/// whose forge tells nothing of it. Its language must be one the instance offers
/// (<see cref="ClientLanguageNotOfferedException"/>): a repository already initialised goes on without. The Kiota the
/// instance runs must be the one Foundry pins (<c>PinnedGenerator.Require</c>, Q1). Then Kiota writes the client of the
/// contract in force, as the catalogue serves it to the owner team, in <c>Generated/</c>; Foundry adds the files it creates
/// once; and the pull request of the initialisation is opened with its manifest, in the pull request language of the owner
/// team. Nothing is written on a refusal; the pull request is the record of the initialisation.
/// </summary>
public sealed class InitialiseSdkRepositoryUseCase(
    IUserAuthorization authorization,
    ISdkRepositoriesGateway repositories,
    ISdkInitialisationSources sources,
    ISdkProjectsGateway projects,
    ISdkInitialisationsGateway initialisations)
{
    /// <summary>The writes on the forge: the files of a whole project, then its pull request.</summary>
    private static readonly TimeSpan ForgeWrites = TimeSpan.FromSeconds(30);

    public async Task HandleAsync(InitialiseSdkRepositoryCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        authorization.RequireInternalUser();
        authorization.RequireReviewer();
        var (target, teams) = (command.Target, authorization.ChangeableTeamSpaces());
        var owner = await sources.OwnerTeamOfAsync(target.Api, teams, cancellationToken) ?? throw new SdkInitialisationReservedToOwnerTeamException(target.Api);
        var repository = (await repositories.ReadAsync(cancellationToken)).Serving(target) ?? throw new SdkRepositoryNotGivenException(target);
        if (!(await initialisations.StateOfAsync(repository, cancellationToken)).ShouldOpenInitialisation(repository.Repository))
        {
            return;
        }

        sources.Offered().Require(target.Language);
        var generator = sources.Generator();
        generator.Require(await sources.InstalledAsync(cancellationToken));
        var contract = await sources.ContractOfAsync(target.Api, teams, cancellationToken);
        var project = SdkProject.Of(target);
        var files = (await projects.GeneratedAsync(project, contract, cancellationToken)).And(projects.CreatedOnce(project, contract, repository.Repository.Forge));
        var initialisation = new SdkInitialisation(repository, new SdkManifest(new SdkBuild(contract.Api, generator.Version), files));
        using WriteBudget budget = WriteBudget.After(ForgeWrites, cancellationToken);
        await initialisations.OpenAsync(command.Id, initialisation, owner, budget.Token);
    }
}
