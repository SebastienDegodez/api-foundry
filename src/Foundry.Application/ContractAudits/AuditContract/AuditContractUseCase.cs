using Foundry.Application.Shared.ContractAudits;
using Foundry.Domain.Contract;

namespace Foundry.Application.ContractAudits;

/// <summary>
/// Audits one contract, whatever its source, with a given ruleset: what the command line does for <c>foundry audit</c>
/// (E1.9). Writes nothing and keeps nothing.
/// </summary>
public sealed class AuditContractUseCase(IContractOutlines outlines, Ruleset ruleset)
{
    public ContractAudit Audit(ContractOrigin origin, string content)
    {
        var outline = outlines.Outline(content);
        return new ContractAudit(new AuditedContract(outline.Api, origin), ruleset.Audit(outline));
    }
}
