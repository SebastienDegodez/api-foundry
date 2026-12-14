using Foundry.Application.Proposal.Published;
using Foundry.Application.Proposal;
using Foundry.Domain.Design;

namespace Foundry.Application.Design;

/// <summary>
/// Test design's side of the Anti-Corruption Layer with Proposal and decision: an example as the published review item
/// draft, with its values and their origins (E1.8), its notes, the versioned algorithm that produced it (E1.12) and its
/// scenario (E1.3).
/// </summary>
internal static class ExampleDrafts
{
    internal static ReviewItemDraft Draft(Example example)
    {
        var traces = example.Values();
        return new ReviewItemDraft(
            example.Operation(),
            example.Name(),
            example.Technique().Text,
            example.Algorithm(),
            [.. traces.Values.Select(trace => new ValueDraft(trace.Path.Text, trace.Value().Json, trace.Origin().Source))],
            [.. traces.Notes.Select(note => new NoteDraft(note.Path.Text, note.Reason))],
            example.Scenario() is { } trace ? new ScenarioDraft(trace.Reference.Text(), trace.Link.Text()) : null);
    }
}
