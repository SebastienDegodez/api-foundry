using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Contract;

namespace Foundry.Application.Shared.ContractAudits;

/// <summary>
/// Handles <see cref="AuditImportedContractQuery"/> (EP-001-S03, FR-102): reads the text of the contract through
/// <see cref="RetrieveImportedContractTextUseCase"/>, answers « unchanged » when its print (<see cref="ContractPrint"/>)
/// is the one given, otherwise outlines it (<see cref="IContractOutlines"/>) and audits it with the ruleset
/// <see cref="TeamRulesets"/> chooses for its owner, and answers its counts. An API of an unknown owner is not audited:
/// « unchanged », the catalogue keeps what it had. An audit that cannot be made answers « failed » with the code of its
/// reason, never thrown, so that the audit of the other APIs goes on: no contract in Microcks, a contract that cannot be
/// read or is no OpenAPI contract, rules of the team that cannot be read or are invalid, Microcks not answering for this
/// contract. Writes nothing.
/// </summary>
public sealed class AuditImportedContractUseCase
{
    private readonly RetrieveImportedContractTextUseCase texts;
    private readonly IContractOutlines outlines;
    private readonly TeamRulesets rulesets;

    public AuditImportedContractUseCase(RetrieveImportedContractTextUseCase texts, IContractOutlines outlines, TeamRulesets rulesets)
    {
        this.texts = texts;
        this.outlines = outlines;
        this.rulesets = rulesets;
    }

    public ImportedContractAudit Handle(AuditImportedContractQuery query)
    {
        try
        {
            return rulesets.Of(query.Owner) is { } ruleset ? Audited(query, ruleset) : ImportedContractAudit.Unchanged;
        }
        catch (Exception failure) when (ReasonOf(failure) is { } reason)
        {
            return ImportedContractAudit.Failed(reason);
        }
    }

    private ImportedContractAudit Audited(AuditImportedContractQuery query, Ruleset ruleset) =>
        texts.Handle(new RetrieveImportedContractTextQuery(query.Api)) is { } text
            ? Audited(ContractPrint.Of(text.Content), text, query.AuditedPrint, ruleset)
            : ImportedContractAudit.Failed(ContractNoLongerFoundException.Reason);

    private ImportedContractAudit Audited(ContractPrint print, ImportedContractText text, string? auditedPrint, Ruleset ruleset)
    {
        if (print.IsWritten(auditedPrint))
        {
            return ImportedContractAudit.Unchanged;
        }

        var findings = ruleset.Audit(outlines.Outline(text.Content)).Findings;
        return ImportedContractAudit.Audited(print.Digest, findings.Errors(), findings.Warnings());
    }

    /// <summary>The code of the reason an audit could not be made; none for a failure that is not the audit's.</summary>
    private static string? ReasonOf(Exception failure) => failure switch
    {
        ContractNotReadableException => ContractNotReadableException.Code,
        ContractNotSupportedException => ContractNotSupportedException.Reason,
        AuditRulesNotReadableException => AuditRulesNotReadableException.Reason,
        AuditRulesInvalidException => AuditRulesInvalidException.Reason,
        MicrocksUnavailableException => MicrocksUnavailableException.Reason,
        _ => null,
    };
}
