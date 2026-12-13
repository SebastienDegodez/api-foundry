using Foundry.Application.Proposal.Published;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// A proposed contract as the catalogue may show it, told by the contract itself (EP-001-S15, FR-107): its flow, its team
/// space, its dates, the state of its review and its shape. The ruling's reason and reviewer are read by no one here
/// (NFR-02).
/// </summary>
internal sealed class ProposedApiReading : IProposedContractRecording
{
    /// <summary>The version every contract consolidated from traffic carries in its <c>info.version</c> (E2.4).</summary>
    internal const string Version = "0.1.0";

    private TeamSpaceId? teamSpace;
    private ProposedContractContent? content;
    private ReviewTimeline? timeline;

    internal static ProposedApiViewModel Of(ProposedContract contract)
    {
        var reading = new ProposedApiReading();
        contract.RecordTo(reading);
        return reading.ViewModel();
    }

    public void Identity(ProposedContractId id, TeamSpaceId teamSpaceId) => teamSpace = teamSpaceId;

    public void Content(ProposedContractContent content) => this.content = content;

    public void Timeline(ReviewTimeline timeline) => this.timeline = timeline;

    private ProposedApiViewModel ViewModel()
    {
        var ruling = timeline!.Ruling;
        return new ProposedApiViewModel(
            content!.Flow.Name.Value,
            teamSpace!,
            Version,
            timeline.ProposedAt,
            ruling is null ? ProposedApiState.Pending : StateOf(ruling.Verdict.Decision),
            ruling?.Stamp.DecidedAt,
            [.. content.Structure.Operations.Map(Operation)]);
    }

    private static ProposedApiState StateOf(VerdictKind decision) =>
        decision == VerdictKind.Rejected ? ProposedApiState.Rejected : ProposedApiState.Accepted;

    private static ProposedApiOperation Operation(ProposedOperation operation) => new(
        operation.Route.Method.Value,
        operation.Route.Path.Value,
        [.. operation.Evidence.Fields.Map(field => new ProposedApiField(
            field.Placement.Place.Value, field.Placement.Path.Value, field.Schema.Presence == FieldPresence.Required, [.. field.Schema.Types.Names()]))]);
}
