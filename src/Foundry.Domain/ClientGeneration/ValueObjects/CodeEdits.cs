using System.Collections;
using System.Text;

namespace Foundry.Domain.ClientGeneration;

/// <summary>The changes made to the text of one file, first-class collection, each once, in the order of the text (FR-505).</summary>
public sealed class CodeEdits(IEnumerable<CodeEdit> edits) : IEnumerable<CodeEdit>
{
    private readonly IReadOnlyList<CodeEdit> edits = [.. edits.Distinct().OrderBy(edit => edit.Span.Start).ThenBy(edit => edit.Span.End)];

    public IEnumerator<CodeEdit> GetEnumerator() => edits.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>Whether one of them cannot be made with one of the others.</summary>
    internal bool Conflict(CodeEdits others) => edits.Any(edit => others.edits.Any(edit.Conflicts));

    /// <summary>Those made in this piece of the text.</summary>
    internal CodeEdits In(CodeSpan piece) => new(edits.Where(edit => edit.Span.Meets(piece)));

    /// <summary>The piece of the text that holds this one and each of them.</summary>
    internal CodeSpan Around(CodeSpan piece) => edits.Aggregate(piece, (wider, edit) => wider.With(edit.Span));

    /// <summary>The piece of the text they change.</summary>
    internal CodeSpan Whole() => Around(edits[0].Span);

    /// <summary>This piece of the text once they are made.</summary>
    internal string Made(string text, CodeSpan piece)
    {
        var (made, from) = (new StringBuilder(), piece.Start);
        foreach (var edit in edits)
        {
            made.Append(text, from, edit.Span.Start - from).Append(edit.Text);
            from = edit.Span.End;
        }
        return made.Append(text, from, piece.End - from).ToString();
    }

    /// <summary>The piece of the text that became this one once they were made: whole edits, when it holds a part of one.</summary>
    internal CodeSpan Before(CodeSpan made) => new(Place(made.Start, edit => edit.Span.Start), Place(made.End, edit => edit.Span.End));

    /// <summary>Where a place of the text made was; in what an edit wrote or beside it, where <paramref name="side"/> says.</summary>
    private int Place(int made, Func<CodeEdit, int> side)
    {
        var shift = 0;
        foreach (var edit in edits.TakeWhile(edit => edit.Span.Start + shift <= made))
        {
            var end = edit.Span.Start + shift + edit.Text.Length;
            shift = end - edit.Span.End;
            made = made <= end ? side(edit) + shift : made;
        }
        return made - shift;
    }
}
