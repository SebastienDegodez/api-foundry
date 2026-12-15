using Foundry.Domain.Contract;

namespace Foundry.Application.ContractAudits;

/// <summary>Port: what <c>foundry audit</c> prints of an audit (E1.9), one line per entry.</summary>
public interface IConsoleAuditReportGateway
{
    /// <summary>The lines of the report.</summary>
    IReadOnlyList<string> Lines(ContractAudit audit);
}

/// <summary>Port: the findings of one contract audit as a SARIF 2.1.0 log (E1.19).</summary>
public interface ISarifAuditReportGateway
{
    /// <summary>The SARIF log of this audit, as text.</summary>
    string Write(ContractAudit audit);
}
