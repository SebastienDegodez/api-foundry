using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>A proposed contract as its read models show it, told by the contract itself (FR-107, E1.13).</summary>
internal sealed class ProposedContractReading : IProposedContractRecording
{
    private ProposedContractId? id;
    private ProposedContractContent? content;
    private ReviewTimeline? timeline;

    /// <summary>The contract whole.</summary>
    internal static ProposedContractViewModel Whole(ProposedContract contract)
    {
        var reading = new ProposedContractReading();
        contract.RecordTo(reading);
        return reading.ViewModel();
    }

    public void Identity(ProposedContractId id, TeamSpaceId teamSpaceId) => this.id = id;

    public void Content(ProposedContractContent content) => this.content = content;

    public void Timeline(ReviewTimeline timeline) => this.timeline = timeline;

    private ProposedContractViewModel ViewModel()
    {
        var ruling = timeline!.Ruling;
        return new ProposedContractViewModel(
            id!.Value,
            content!.Flow.Name.Value,
            timeline.ProposedAt,
            ruling?.Verdict.Decision.ItemDecision() ?? Decision.Pending,
            ruling?.Stamp.Reviewer.Name,
            ruling?.Stamp.DecidedAt,
            [.. content.Structure.Operations.Map(Operation)],
            content.Structure.Document.Value);
    }

    private static ProposedOperationView Operation(ProposedOperation operation) => new(
        operation.Route.Method.Value,
        operation.Route.Path.Value,
        operation.Evidence.Calls.Count,
        [.. operation.Evidence.Fields.Map(Field)]);

    private static ProposedFieldView Field(ProposedField field) => new(
        field.Placement.Place.Value,
        field.Placement.Path.Value,
        field.Schema.Presence == FieldPresence.Required,
        [.. field.Schema.Types.Names()]);
}
