using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.TeamContext;

namespace Foundry.Application.Design;

/// <summary>
/// Port: the reads a proposal of examples makes before it generates (API ownership rule, repository bindings, §11
/// Isolation): the APIs Microcks holds and their owners, the repository owners, the team's repository settings and
/// bindings, the repository contracts and the contracts Microcks imported. Read-only and synchronous; the refusals are
/// raised by the owners these reads return.
/// </summary>
public interface IExampleOwnershipReads
{
    IOwnedApis Owned();

    IRepositoryOwners Owners();

    ITeamRepositoryReads TeamReads();

    IRepositoryContractsGateway Repositories();

    IMicrocksContractsGateway Microcks();
}
