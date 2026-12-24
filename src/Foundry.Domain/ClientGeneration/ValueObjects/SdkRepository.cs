using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// The repository an administrator created on their forge and gave to Foundry to hold the SDK of one API in one language
/// (PRD of the portal P4, P4.10, EP-007): Foundry never creates it. Until the owner team initialises it, it is « to
/// initialise ».
/// </summary>
public sealed record SdkRepository(SdkTarget Target, RepositoryName Repository)
{
    /// <summary>
    /// Whether its own CI regenerates its client when a new contract is in force: on GitHub alone for now, so that Foundry
    /// follows no contract for the others.
    /// </summary>
    public bool RegeneratesItself => Repository.Forge == Forge.GitHub;

    /// <summary>Whether this repository is the one of that API in that language.</summary>
    public bool Serves(SdkTarget target) => Target == target;

    /// <summary>Whether this repository is that one, as its forge compares names.</summary>
    public bool Is(RepositoryName repository) => Repository.IsThatOf(repository);
}
