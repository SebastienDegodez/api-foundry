using Foundry.Application.Shared.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.ContractAudits;

/// <summary>
/// Port: what the owned audits read (API ownership rule, §11 Isolation): the kept audits of a team space, the imported APIs
/// with their owners, the repository a team space declares, the owner of a repository and the primary source. Read-only: the
/// adapter only forwards each read, and <see cref="OwnedAuditLists"/> decides.
/// </summary>
public interface IOwnedAuditSources
{
    /// <summary>The audits kept for a team space.</summary>
    ValueTask<AuditsKept> KeptAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>Every API imported into Microcks, with its owner; refused when Microcks does not answer.</summary>
    ValueTask<IReadOnlyList<OwnedApi>> ImportedApisAsync(CancellationToken cancellationToken);

    RepositoryName? DeclaredRepository(TeamSpaceId teamSpaceId);

    /// <summary>The owner of a repository.</summary>
    ValueTask<ApiOwner> OwnerOfRepositoryAsync(RepositoryName repository, CancellationToken cancellationToken);

    PrimarySource PrimarySourceOf(TeamSpaceId teamSpaceId);
}
