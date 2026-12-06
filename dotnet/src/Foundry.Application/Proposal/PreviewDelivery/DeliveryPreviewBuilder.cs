using System.Text.RegularExpressions;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Listens to what a proposal tells about itself and builds the preview of its delivery. Foundry does not read the
/// target repository yet: every proposed file is new, so its diff is all additions.
/// </summary>
internal sealed class DeliveryPreviewBuilder : IProposalDescription
{
    private readonly List<DeliveryPreviewViewModel.Change> changes = [];
    private readonly Dictionary<ReviewItemKey, Provenance> provenances = [];
    private ProposalId? proposalId;
    private ProposedContent? content;
    private bool approved;

    public void IdentifiedBy(ProposalId id)
    {
        proposalId = id;
    }

    public void Content(ProposedContent proposedContent)
    {
        content = proposedContent;
    }

    /// <summary>A rejected item changes nothing: its examples never leave Foundry (E1.13).</summary>
    public void Item(ReviewItemKey key, Provenance provenance, Decision decision)
    {
        if (decision != Decision.Rejected)
        {
            provenances[key] = provenance;
        }
    }

    /// <summary>The change of an item: the item's provenance gives its reason and algorithm.</summary>
    public void Change(ReviewItemKey key, Severity severity)
    {
        if (provenances.TryGetValue(key, out var provenance))
        {
            changes.Add(new DeliveryPreviewViewModel.Change(key, provenance.Technique(), provenance.Algorithm(), severity));
        }
    }

    public void Approved(bool isApproved)
    {
        approved = isApproved;
    }

    /// <summary>The preview of the files that would leave, with the verdict of their checks.</summary>
    internal DeliveryPreviewViewModel Build(ProposedFiles delivered, DeliveryVerdict checks)
    {
        return new DeliveryPreviewViewModel(proposalId!, content!.Subject, delivered.Select(NewFile).ToValueList(),
            changes.ToValueList(), checks, approved);
    }

    private static DeliveryPreviewViewModel.FilePreview NewFile(ProposedFile file)
    {
        var diff = Lines(file.Content)
            .Select(line => new DeliveryPreviewViewModel.DiffLine(DeliveryPreviewViewModel.LineKind.Added, line))
            .ToValueList();
        return new DeliveryPreviewViewModel.FilePreview(file.Path, diff.Count, 0, diff);
    }

    /// <summary>Java's <c>String.lines()</c>: split on <c>\n</c>, <c>\r</c> or <c>\r\n</c>, no trailing empty line.</summary>
    private static string[] Lines(string text)
    {
        string[] lines = Regex.Split(text, "\r\n|\r|\n");
        return lines[^1].Length == 0 ? lines[..^1] : lines;
    }
}
