using System.Diagnostics.CodeAnalysis;
using Foundry.Application.Shared.Design;

namespace Foundry.Application.Shared.ContractAudits;

/// <summary>
/// Handles <see cref="AuditImportedContractQuery"/> (EP-001-S03, FR-102): reads the text of the contract through
/// <see cref="RetrieveImportedContractTextUseCase"/>, answers « unchanged » when its print is the one given, otherwise
/// outlines it (<see cref="IContractOutlines"/>) and audits it with the ruleset <see cref="TeamRulesets"/> chooses for its
/// owner, and answers its counts, or the reason of its failure. Writes nothing.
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

    /// <summary>Skeleton (DISTILL): answers the empty value until DELIVER audits.</summary>
    [SuppressMessage("Performance", "CA1822", Justification = "Skeleton (DISTILL): DELIVER reads the instance")]
    public ImportedContractAudit Handle(AuditImportedContractQuery query) => null!;
}
