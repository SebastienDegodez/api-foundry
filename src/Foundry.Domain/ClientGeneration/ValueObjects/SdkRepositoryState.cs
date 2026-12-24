using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// Where an SDK repository stands (EP-007), as its forge tells it: « to initialise » until its initialisation is proposed;
/// « initialising » while the pull request of its initialisation is open (its address); « autonomous » once that pull request
/// is merged, its manifest on the default branch naming the version of the contract its code was generated from; « unknown »
/// while its forge tells nothing of it (it does not answer, or Foundry's application cannot read the repository).
/// </summary>
public abstract record SdkRepositoryState
{
    private protected SdkRepositoryState()
    {
    }

    public static SdkRepositoryState ToInitialize { get; } = new AwaitingInitialisation();

    /// <summary>The forge tells nothing of the repository.</summary>
    public static SdkRepositoryState Unknown { get; } = new UnknownRepositoryState();

    /// <summary>The pull request of the initialisation, open at this address.</summary>
    public static SdkRepositoryState Initializing(Uri pullRequest) => new InitialisationOpen(pullRequest);

    /// <summary>The repository holds its manifest: its code was generated from this version of the contract.</summary>
    public static SdkRepositoryState Autonomous(ApiVersion contract) => new AutonomousRepository(contract);

    /// <summary>
    /// Whether an initialisation is to open now: yes for a repository to initialise, no while one is open (a second one is
    /// never opened, Q4); refused with <see cref="SdkRepositoryAlreadyInitialisedException"/> for an autonomous repository,
    /// and with <see cref="SdkRepositoryStateUnknownException"/> while its forge tells nothing of it (a pull request may be
    /// open already).
    /// </summary>
    public abstract bool ShouldOpenInitialisation(RepositoryName repository);

    /// <summary>
    /// Whether its CI has something to regenerate now that this version is in force: yes for an autonomous repository on
    /// another version, no for one that has no code of its team yet; refused with
    /// <see cref="SdkRepositoryStateUnknownException"/> while its forge tells nothing of it.
    /// </summary>
    public virtual bool ShouldRegenerate(RepositoryName repository, ApiVersion inForce) => false;
}

/// <summary>Given to Foundry, not initialised yet.</summary>
public sealed record AwaitingInitialisation : SdkRepositoryState
{
    public override bool ShouldOpenInitialisation(RepositoryName repository) => true;
}

/// <summary>The pull request of its initialisation is open.</summary>
public sealed record InitialisationOpen(Uri PullRequest) : SdkRepositoryState
{
    public override bool ShouldOpenInitialisation(RepositoryName repository) => false;
}

/// <summary>Its initialisation is merged: the team owns the repository, generated from this version of the contract.</summary>
public sealed record AutonomousRepository(ApiVersion Contract) : SdkRepositoryState
{
    public override bool ShouldOpenInitialisation(RepositoryName repository) =>
        throw new SdkRepositoryAlreadyInitialisedException(repository, Contract);

    public override bool ShouldRegenerate(RepositoryName repository, ApiVersion inForce) => Contract != inForce;
}

/// <summary>Its forge tells nothing of it: Foundry does not know where it stands.</summary>
public sealed record UnknownRepositoryState : SdkRepositoryState
{
    public override bool ShouldOpenInitialisation(RepositoryName repository) =>
        throw new SdkRepositoryStateUnknownException(repository);

    public override bool ShouldRegenerate(RepositoryName repository, ApiVersion inForce) =>
        throw new SdkRepositoryStateUnknownException(repository);
}
