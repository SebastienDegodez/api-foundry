using Microsoft.CodeAnalysis.Text;

namespace Foundry.MigrationFixes;

/// <summary>What takes the place of a piece of the consumer's file, empty when the piece is only removed.</summary>
internal readonly record struct Edit(TextSpan Span, string Text)
{
    public static Edit Insert(int place, string text) => new(new TextSpan(place, 0), text);

    public static Edit Remove(int start, int end) => new(TextSpan.FromBounds(start, end), string.Empty);
}

/// <summary>The edits a change makes to the call at this place of its file; none when it only lacks a value to give, as nothing in scope has the name of its member.</summary>
internal sealed class CallEdits
{
    public CallEdits(Asked change, int place, IReadOnlyList<Edit> edits)
    {
        Change = change;
        Place = place;
        Edits = edits;
    }

    public Asked Change { get; }

    /// <summary>Where the compiler refuses the call: its line is the one of the touched call.</summary>
    public int Place { get; }

    public IReadOnlyList<Edit> Edits { get; }
}
