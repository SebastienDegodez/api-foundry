using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Port: what tells the owner of a contract found in a repository (§11 Isolation, A4.1). Its API is known only once it is read, and an
/// API assigned to a team space no longer belongs to the space of its repository: whoever lists such contracts asks for the
/// assignments beside the owner of the repository. Whoever asks about an API of Microcks needs <see cref="IOwnedApis"/> alone, whose
/// answers already follow the assignments.
/// </summary>
public interface IContractOwners : IOwnedApis
{
    /// <summary>The APIs an administrator assigned, which tell the owner of a contract read in a repository before the repository does.</summary>
    ValueTask<AssignedApis> AssignedAsync(CancellationToken cancellationToken);
}
