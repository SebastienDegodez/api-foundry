using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Read model of <see cref="ReportValueNotesQuery"/>: each note on a value of an item that would leave, in item order, with
/// the item it belongs to (<c>RequiredValueToComplete</c>, <c>DeducedValueToReview</c>, <c>GenericPlaceholder</c>…).
/// </summary>
public sealed record ValueNotesReportViewModel(ValueList<ValueNotesReportViewModel.Line> Notes)
{
    /// <summary>One note: the item, where the value sits in its example and the reason.</summary>
    public sealed record Line(ReviewItemKey Item, string Path, string Reason);
}
