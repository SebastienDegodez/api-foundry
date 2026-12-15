using Foundry.Application.ContractAudits.Published;
using Foundry.Application.ContractAudits;
using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ContractAudits;

/// <summary>
/// The implementation of <see cref="IContractCorrections"/> (E1.9, E1.15): the last audit of that key in the caller's team space
/// (<see cref="ContractAuditNotFoundException"/> otherwise, §11 Isolation) and the primary source of its API
/// (<see cref="ContractIsSecondarySourceException"/> otherwise, E2.4), the contract as its source holds it now
/// (<see cref="ContractNoLongerFoundException"/> otherwise, <see cref="ImportedContractsUnavailableException"/> when Microcks
/// does not answer), the corrections the domain decides from its outline, applied to its original text by the
/// <see cref="IContractEditor"/>. The audit already proves the contract is the caller's to change: an audit disappears
/// from the team space when its API moves to another team. Writes nothing, records nothing.
/// </summary>
public sealed class ContractCorrectionAnswers(
    IOwnedAuditSources audits,
    IImportedContractTexts imported,
    ITeamContracts teams,
    IContractOutlines outlines,
    IContractEditor editor) : IContractCorrections
{
    public async ValueTask<ContractCorrectionViewModel> CorrectAsync(CorrectContractQuery query, CancellationToken cancellationToken)
    {
        var audit = (await OwnedAuditLists.PrimaryAsync(OwnedAuditReads.Of(audits), query.TeamSpaceId, query.Contract, cancellationToken)).Audit;
        var audited = audit.Contract;
        var located = await LocatedContract.OfAsync(
            audited.Origin.Source.Identifier,
            audited.Origin.Artifact,
            () => imported.TextOfAsync(audited.Api, cancellationToken),
            () => teams.AtAsync(query.TeamSpaceId, audited.Origin.Artifact, cancellationToken))
            ?? throw new ContractNoLongerFoundException(query.Contract);
        var current = located.Content;
        var planned = new ContractCorrector(outlines.Outline(current)).Plan(audit.Report.Findings);
        var edited = editor.Edit(current, planned.Edits());
        var applied = planned.Refusing(edited.Refused);
        return new ContractCorrectionViewModel(
            query.Contract,
            audited.Api,
            audited.Origin.Source.Identifier,
            audited.Origin.Artifact,
            located.Branch,
            current,
            edited.Revised,
            [.. applied.Values.Select(View)]);
    }

    private static FindingCorrectionViewModel View(FindingCorrection correction)
    {
        var finding = correction.Finding;
        var first = finding.Observation.Locations.Values[0];
        return new FindingCorrectionViewModel(
            finding.Citation.Rule.Identity.Id,
            finding.Citation.Rule.Identity.Text(),
            finding.Observation.Arguments.Values,
            first.Site.Name,
            first.Line.Number,
            finding.Observation.Locations.Values.Count,
            correction.Verdict.Outcome.Identifier(),
            correction.Verdict.Edit is { } edit ? Correction(edit) : string.Empty);
    }

    private static string Correction(IContractEdit edit) =>
        edit switch
        {
            ReferenceReplacement replacement => replacement.Corrected,
            ResponseAddition addition => addition.Response.Status,
            // Stryker disable once String : the arm of an edit an audit correction never makes
            _ => string.Empty,
        };
}
