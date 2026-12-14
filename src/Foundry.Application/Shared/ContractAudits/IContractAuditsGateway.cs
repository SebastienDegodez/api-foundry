using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.ContractAudits;

/// <summary>Port: the last audit of each contract of a team space (E1.9).</summary>
public interface IContractAuditsGateway
{
    /// <summary>
    /// Replaces, at once, the audits of one source: those of a source that answered. <paramref name="readFrom"/> is the
    /// repository the git audits were read from.
    /// </summary>
    void Replace(TeamSpaceId teamSpaceId, SourceKind source, RepositoryName? readFrom, IReadOnlyList<ContractAudited> audited);

    AuditsKept Kept(TeamSpaceId teamSpaceId);

    /// <summary>The async twin of <see cref="Replace"/>: the same replacement, written without blocking.</summary>
    ValueTask ReplaceAsync(
        TeamSpaceId teamSpaceId, SourceKind source, RepositoryName? readFrom, IReadOnlyList<ContractAudited> audited, CancellationToken cancellationToken);

    /// <summary>The async twin of <see cref="Kept"/>: the same audits, read without blocking.</summary>
    ValueTask<AuditsKept> KeptAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
