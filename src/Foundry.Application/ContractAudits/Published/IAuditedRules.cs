using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ContractAudits.Published;

/// <summary>
/// Published query interface of Contract governance (E1.9): the rules the last audit of each contract of a team space found broken,
/// so that another context does not tell the same defect twice. Implemented by <c>AuditedRules</c>.
/// </summary>
public interface IAuditedRules
{
    /// <summary>The identifiers of the rules (<c>security.rate-limits</c>), by API and version, whatever the source its contract was read from; an API without audit is not among them.</summary>
    ValueTask<IReadOnlyDictionary<ApiIdentity, IReadOnlySet<string>>> FoundInAsync(TeamSpaceId teamSpace, CancellationToken cancellationToken);
}
