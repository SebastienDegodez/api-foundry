using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// Where an SDK repository stands (EP-007), as its forge tells it: « to initialise » until its initialisation is proposed;
/// « initialising » while the pull request of its initialisation is open (its address); « autonomous » once that pull request
/// is merged, its manifest on the default branch naming the version of the contract its code was generated from.
/// </summary>
public abstract record SdkRepositoryState
{
    private protected SdkRepositoryState()
    {
    }

    public static SdkRepositoryState ToInitialize { get; } = new AwaitingInitialisation();

    /// <summary>The pull request of the initialisation, open at this address.</summary>
    public static SdkRepositoryState Initializing(Uri pullRequest) => new InitialisationOpen(pullRequest);

    /// <summary>The repository holds its manifest: its code was generated from this version of the contract.</summary>
    public static SdkRepositoryState Autonomous(ApiVersion contract) => new AutonomousRepository(contract);

    /// <summary>
    /// Whether an initialisation is to open: yes for a repository to initialise, no while one is open (a second one is never
    /// opened, Q4); refused with <see cref="SdkRepositoryAlreadyInitialisedException"/> for an autonomous repository.
    /// </summary>
    public abstract bool RequireInitialisation(RepositoryName repository);
}

/// <summary>Given to Foundry, not initialised yet.</summary>
public sealed record AwaitingInitialisation : SdkRepositoryState
{
    public override bool RequireInitialisation(RepositoryName repository) => true;
}

/// <summary>The pull request of its initialisation is open.</summary>
public sealed record InitialisationOpen(Uri PullRequest) : SdkRepositoryState
{
    public override bool RequireInitialisation(RepositoryName repository) => false;
}

/// <summary>Its initialisation is merged: the team owns the repository, generated from this version of the contract.</summary>
public sealed record AutonomousRepository(ApiVersion Contract) : SdkRepositoryState
{
    public override bool RequireInitialisation(RepositoryName repository) =>
        throw new SdkRepositoryAlreadyInitialisedException(repository, Contract);
}
