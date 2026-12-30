using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ContractScores;

/// <summary>Port: what the audit of a team space already tells of its contracts, read in Contract governance. The points never depend on it.</summary>
public interface IAuditedDefects
{
    /// <summary>The rules the last audit of each contract found broken (<c>security.rate-limits</c>), by API and version; an API without audit is not among them.</summary>
    Task<IReadOnlyDictionary<ApiIdentity, IReadOnlySet<string>>> OfAsync(TeamSpaceId teamSpace, CancellationToken cancellationToken);
}
