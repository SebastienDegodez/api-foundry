using Foundry.Application.Shared.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.ContractAudits;

/// <summary>
/// Port: what the owned audits read (API ownership rule, §11 Isolation): the kept audits of a team space, the imported APIs
/// with their owners, the repository a team space declares, the owner of a repository and the primary source. Read-only and
/// synchronous while its callers are: the adapter only forwards each read, and <see cref="OwnedAuditLists"/> decides.
/// </summary>
public interface IOwnedAuditSources
{
    AuditsKept Kept(TeamSpaceId teamSpaceId);

    /// <summary>Every API imported into Microcks, with its owner; refused when Microcks does not answer.</summary>
    IReadOnlyList<OwnedApi> ImportedApis();

    RepositoryName? DeclaredRepository(TeamSpaceId teamSpaceId);

    ApiOwner OwnerOfRepository(RepositoryName repository);

    PrimarySource PrimarySourceOf(TeamSpaceId teamSpaceId);
}
