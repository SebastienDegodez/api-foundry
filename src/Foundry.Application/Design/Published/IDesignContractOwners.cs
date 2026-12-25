using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design.Published;

/// <summary>
/// Query published by Test design: <see cref="IDesignOwnedApis"/>, and the APIs assigned, for the contexts that keep something
/// about the contracts of a repository (§11 Isolation, A4.1). Implemented by OwnedApisOfDesign of Test design.
/// </summary>
public interface IDesignContractOwners : IDesignOwnedApis
{
    /// <summary>The APIs an administrator assigned, which tell the owner of a contract read in a repository before the repository does.</summary>
    ValueTask<AssignedApis> AssignedAsync(CancellationToken cancellationToken);
}
