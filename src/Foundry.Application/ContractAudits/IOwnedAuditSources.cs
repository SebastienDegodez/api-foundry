using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ContractAudits;

/// <summary>
/// Port: what the owned audits read (API ownership rule, §11 Isolation): the kept audits of a team space, the imported APIs
/// with their owners, the repository a team space declares, the owner of a repository, the APIs assigned and the primary source. Read-only: the
/// adapter only forwards each read, and <see cref="OwnedAuditLists"/> decides.
/// </summary>
public interface IOwnedAuditSources
{
    /// <summary>The audits kept for a team space.</summary>
    ValueTask<AuditsKept> KeptAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>Every API imported into Microcks, with its owner; refused with <see cref="ImportedContractsUnavailableException"/> when Microcks does not answer.</summary>
    ValueTask<IReadOnlyList<ImportedApiOwner>> ImportedApisAsync(CancellationToken cancellationToken);

    /// <summary>The repository a team space declares for its contracts; none before its setup.</summary>
    ValueTask<RepositoryName?> DeclaredRepositoryAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>The owner of a repository.</summary>
    ValueTask<ApiOwner> OwnerOfRepositoryAsync(RepositoryName repository, CancellationToken cancellationToken);

    /// <summary>The APIs an administrator assigned to a team space, which it alone may audit (A4.1).</summary>
    ValueTask<AssignedApis> AssignedAsync(CancellationToken cancellationToken);

    /// <summary>The source the team space holds as primary for its contracts.</summary>
    ValueTask<PrimarySource> PrimarySourceOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
