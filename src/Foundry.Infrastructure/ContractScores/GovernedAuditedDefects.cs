using Foundry.Application.ContractAudits.Published;
using Foundry.Application.ContractScores;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.ContractScores;

/// <summary>Adapter of <see cref="IAuditedDefects"/>: the rules Contract governance publishes as found by its last audits (<see cref="IAuditedRules"/>).</summary>
internal sealed class GovernedAuditedDefects(IAuditedRules rules) : IAuditedDefects
{
    public async Task<IReadOnlyDictionary<ApiIdentity, IReadOnlySet<string>>> OfAsync(TeamSpaceId teamSpace, CancellationToken cancellationToken) =>
        await rules.FoundInAsync(teamSpace, cancellationToken);
}
