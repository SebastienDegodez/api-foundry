using Foundry.Application.ContractAudits.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ContractAudits;

/// <summary>
/// The implementation of <see cref="IAuditedRules"/>: the audits the team space sees (<see cref="OwnedAuditLists"/>), as the rules they cite.
/// No entry point: the downstream adapters call it through the interface.
/// </summary>
public sealed class AuditedRules(IOwnedAuditSources audits) : IAuditedRules
{
    public async ValueTask<IReadOnlyDictionary<ApiIdentity, IReadOnlySet<string>>> FoundInAsync(TeamSpaceId teamSpace, CancellationToken cancellationToken) =>
        (await OwnedAuditLists.SeenByAsync(OwnedAuditReads.Of(audits), teamSpace, cancellationToken))
            .GroupBy(audited => audited.Audit.Contract.Api)
            .ToDictionary(
                contracts => contracts.Key,
                IReadOnlySet<string> (contracts) => contracts.SelectMany(audited => audited.Audit.Report.Findings.Citations()).Select(cited => cited.Rule.Identity.Id).ToHashSet());
}
