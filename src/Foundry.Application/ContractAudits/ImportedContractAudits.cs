using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Shared.ContractAudits;
using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ContractAudits;

/// <summary>
/// The implementation of <see cref="IImportedContractAudits"/> (EP-001-S03, FR-102): reads the text of the contract through
/// <see cref="IImportedContractTexts"/>, answers « unchanged » when its print (<see cref="ContractPrint"/>)
/// is the one given, before any rule of its team is read, so that a change of the rules alone audits nothing again;
/// otherwise outlines it (<see cref="IContractOutlines"/>) and audits it with the ruleset <see cref="TeamAuditChoices"/>
/// gives for its owner, and answers its counts. An API of an unknown owner is not audited:
/// « unchanged », the catalogue keeps what it had. An audit that cannot be made answers « failed » with the code of its
/// reason, never thrown, so that the audit of the other APIs goes on: no contract in Microcks, a contract that cannot be
/// read or is no OpenAPI contract, rules of the team that cannot be read or are invalid, Microcks not answering for this
/// contract. Writes nothing.
/// </summary>
public sealed class ImportedContractAudits : IImportedContractAudits
{
    private readonly IImportedContractTexts texts;
    private readonly IContractOutlines outlines;
    private readonly IAuditRuleChoices choices;

    public ImportedContractAudits(IImportedContractTexts texts, IContractOutlines outlines, IAuditRuleChoices choices)
    {
        this.texts = texts;
        this.outlines = outlines;
        this.choices = choices;
    }

    public async ValueTask<ImportedContractAudit> AuditAsync(AuditImportedContractQuery query, CancellationToken cancellationToken)
    {
        try
        {
            return query.Owner.IsUnknown() ? ImportedContractAudit.Unchanged : await ComparedAsync(query, cancellationToken);
        }
        catch (Exception failure) when (ReasonOf(failure) is { } reason)
        {
            return ImportedContractAudit.Failed(reason);
        }
    }

    private async ValueTask<ImportedContractAudit> ComparedAsync(AuditImportedContractQuery query, CancellationToken cancellationToken) =>
        await texts.TextOfAsync(query.Api, cancellationToken) is { } text
            ? await AuditedUnlessUnchangedAsync(ContractPrint.Of(text.Content), text, query, cancellationToken)
            : ImportedContractAudit.Failed(ContractNoLongerFoundException.Reason);

    private async ValueTask<ImportedContractAudit> AuditedUnlessUnchangedAsync(
        ContractPrint print, ContractText text, AuditImportedContractQuery query, CancellationToken cancellationToken) =>
        print.IsTheAuditedOne(AuditedPrintOf(query))
            ? ImportedContractAudit.Unchanged
            : Audited(print, text, await RulesetOfAsync(query.Owner, cancellationToken));

    /// <summary>The ruleset of the owner's one team; its choices are read only then, as the domain decides which team's apply.</summary>
    private async ValueTask<Ruleset> RulesetOfAsync(ApiOwner owner, CancellationToken cancellationToken)
    {
        var own = owner.Teams.Count == 1 ? await choices.OfAsync(owner.Teams[0], cancellationToken) : TeamAuditChoices.None();
        return TeamAuditChoices.RulesetOfOwner(owner, _ => own);
    }

    private static ContractPrint? AuditedPrintOf(AuditImportedContractQuery query) =>
        query.AuditedPrint is { } digest ? new ContractPrint(digest) : null;

    private ImportedContractAudit Audited(ContractPrint print, ContractText text, Ruleset ruleset)
    {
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
