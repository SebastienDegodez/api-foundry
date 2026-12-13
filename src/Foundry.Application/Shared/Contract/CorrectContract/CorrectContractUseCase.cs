using Foundry.Application.ContractAudits;
using Foundry.Application.Shared.ContractAudits;
using Foundry.Application.Shared.Design;
using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.Contract;

/// <summary>
/// Handles <see cref="CorrectContractQuery"/> (E1.9, E1.15): the last audit of that key in the caller's team space
/// (<see cref="ContractAuditNotFoundException"/> otherwise, §11 Isolation) and the primary source of its API
/// (<see cref="ContractIsSecondarySourceException"/> otherwise, E2.4), the contract as its source holds it now
/// (<see cref="ContractNoLongerFoundException"/> otherwise, <see cref="MicrocksUnavailableException"/> when Microcks
/// does not answer), the corrections the domain decides from its outline, applied to its original text by the
/// <see cref="IContractEditor"/>. The audit already proves the contract is the caller's to change: an audit disappears
/// from the team space when its API moves to another team. Writes nothing, records nothing.
/// </summary>
public sealed class CorrectContractUseCase(
    OwnedAudits audits,
    IImportedContractTexts imported,
    ITeamContracts teams,
    IContractOutlines outlines,
    IContractEditor editor)
{
    public ContractCorrectionViewModel Correct(CorrectContractQuery query)
    {
        var audit = audits.Primary(query.TeamSpaceId, query.Contract).Audit;
        var audited = audit.Contract;
        var located = Located(query.TeamSpaceId, audited.Origin.Source.Identifier, audited.Origin.Artifact, audited.Api)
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

    private LocatedContract? Located(TeamSpaceId teamSpaceId, string source, string artifact, ApiIdentity api) => source switch
    {
        TeamContract.Microcks => LocatedContract.Imported(() => imported.TextOf(api), artifact),
        TeamContract.Git => LocatedContract.InRepository(teams.Of(teamSpaceId), artifact),
        _ => null,
    };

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
            _ => string.Empty,
        };
}
