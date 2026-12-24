using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Forges;

/// <summary>
/// What a forge answers and does, as Foundry's application, for the regeneration of an SDK (EP-007): the commits of a contract
/// and its bytes at one of them, in the repository of the owner team; the start of the CI of the SDK repository, and what this
/// repository is known by. A forge that cannot be reached is <c>SdkRepositoryForgeUnavailableException</c>.
/// </summary>
internal interface ISdkContractForge
{
    /// <summary>
    /// The last commits that changed the contract, the most recent first, on <paramref name="revision"/> (the default branch
    /// when none); none when Foundry's application cannot read the repository, or it holds no such revision.
    /// </summary>
    Task<IReadOnlyList<ContractCommit>> CommitsOfAsync(ContractSource source, string? revision, CancellationToken cancellationToken);

    /// <summary>The bytes of the contract at that commit; none when the repository holds no such file there, or cannot be read.</summary>
    Task<byte[]?> FileAtAsync(ContractOrigin origin, CancellationToken cancellationToken);

    /// <summary>Starts the CI of the SDK repository on its default branch, told the contract to regenerate from.</summary>
    Task StartAsync(SdkRepository repository, ContractRevision contract, CancellationToken cancellationToken);

    /// <summary>The identifier of the repository and its default branch; none when Foundry's application cannot read it.</summary>
    Task<SdkRepositoryIdentity?> IdentityOfAsync(RepositoryName repository, CancellationToken cancellationToken);
}
