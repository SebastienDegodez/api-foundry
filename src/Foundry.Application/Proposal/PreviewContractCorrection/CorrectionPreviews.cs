using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using static Foundry.Application.Proposal.ContractCorrections;
using static Foundry.Application.Proposal.ContractCorrectionPreviewViewModel;
using static Foundry.Application.Proposal.DeliveryPreviewViewModel;

namespace Foundry.Application.Proposal;

/// <summary>
/// The preview of the pull request of a prepared correction, after an audit or to the traffic (E1.9, E1.15, E2.10): its
/// file, diff, why each change, title and body, and whether it can be delivered: only a contract of the team's repository
/// that the team space allows, with at least one change (E2.4, §11 Isolation); its compatibility with the current contract
/// (E1.14); and the checks of E1.10 on what the pull request would carry. Nothing is written.
/// </summary>
internal sealed class CorrectionPreviews(ITeamRepositoryReads reads, IDeliveryChecks checks)
{
    private static TargetViewModel NoTarget => new(string.Empty, string.Empty, string.Empty);

    public ContractCorrectionPreviewViewModel Preview(TeamSpaceId teamSpaceId, PreparedCorrection prepared)
    {
        var correction = prepared.Correction;
        var differences = prepared.Revision.Differences();
        var target = correction.Branch is { } @base
            ? new TargetViewModel(@base.Repository.Forge.Identifier, @base.Repository.Value, @base.Branch.Value)
            : NoTarget;
        return new ContractCorrectionPreviewViewModel(
            correction.Contract,
            correction.Api.Name.Value,
            correction.Api.Version.Value,
            correction.Source,
            correction.Path,
            target,
            Deliverable(teamSpaceId, correction),
            Branch(prepared),
            differences.Added(),
            differences.Removed(),
            differences.Stream().Select(line => new DiffLine(Enum.Parse<LineKind>(line.Change.ToString()), line.Text)).ToValueList(),
            correction.Corrections,
            correction.Corrected(),
            prepared.Description.Title.Value,
            prepared.Description.Body.Value,
            correction.Revised,
            ContractCorrections.Digest(prepared),
            prepared.Compatibility,
            DeliveryVerdict.Of(checks.Check(prepared.Candidate())));
    }

    private bool Deliverable(TeamSpaceId teamSpaceId, ContractCorrectionViewModel correction) =>
        correction.Corrected() > 0 && correction.Branch is { } @base
            && reads.SettingsOf(teamSpaceId).Reaches(@base.Repository, () => reads.BoundTo(teamSpaceId));

    private static string Branch(PreparedCorrection prepared) =>
        prepared.Correction.Corrected() == 0 ? string.Empty : new RevisedFile(prepared.Path, prepared.Revision).Branch().Value;
}
