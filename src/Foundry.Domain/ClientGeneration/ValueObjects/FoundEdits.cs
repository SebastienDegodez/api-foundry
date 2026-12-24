namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// What the published guides make of the calls, first-class collection (FR-505); <paramref name="missing"/> says why a call that
/// has nothing in it has no fix: no guide applies to it, or it was not looked for.
/// </summary>
public sealed class FoundEdits(IEnumerable<FoundEdit> edits, MissingFix missing)
{
    private readonly ILookup<EditedCall, CodeEdit> edits = edits.ToLookup(found => found.Call, found => found.Edit);

    /// <summary>What a call has in place of a fix when one of its changes has no edit here.</summary>
    internal MissingFix Missing { get; } = missing;

    /// <summary>The edits of this call, for each of its changes; none when one of them has none, as a call is never changed in part, or when they contradict each other.</summary>
    internal CodeEdits? Of(TouchedCall call)
    {
        var found = call.Changes.Select(change => edits[new EditedCall(call.Line, change)]).ToList();
        var all = new CodeEdits(found.SelectMany(edit => edit));
        return found.TrueForAll(edit => edit.Any()) && !all.Conflict(all) ? all : null;
    }
}
