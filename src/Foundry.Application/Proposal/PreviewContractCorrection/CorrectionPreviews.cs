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
internal static class CorrectionPreviews
{
    private static TargetViewModel NoTarget => new(string.Empty, string.Empty, string.Empty);

    public static async ValueTask<ContractCorrectionPreviewViewModel> PreviewAsync(TeamSpaceId teamSpaceId, PreparedCorrection prepared,
        IContractChangeSources sources, CancellationToken cancellationToken)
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
            await DeliverableAsync(teamSpaceId, correction, sources.SettingsOfAsync, sources.BoundToAsync, cancellationToken),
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
            DeliveryVerdict.Of(await sources.CheckAsync(prepared.Candidate(), cancellationToken)));
    }

    private static async ValueTask<bool> DeliverableAsync(TeamSpaceId teamSpaceId, ContractCorrectionDraft correction,
        Func<TeamSpaceId, CancellationToken, ValueTask<AllowedRepositories>> settingsOf, Func<TeamSpaceId, CancellationToken, ValueTask<BoundRepositories>> boundTo,
        CancellationToken cancellationToken) =>
        correction.Corrected() > 0 && correction.Branch is { } @base
            && (await settingsOf(teamSpaceId, cancellationToken)).Reaches(@base.Repository, await boundTo(teamSpaceId, cancellationToken));

    private static string Branch(PreparedCorrection prepared) =>
        prepared.Correction.Corrected() == 0 ? string.Empty : new RevisedFile(prepared.Path, prepared.Revision).Branch().Value;
}
