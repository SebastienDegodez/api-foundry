using System.Text;

namespace Foundry.Domain.Design;

/// <summary>
/// Reads a pattern into the parts that write a text it matches: alternatives, sequences, groups (capturing,
/// <c>(?:)</c> or atomic), classes, escapes, <c>.</c>, literals, repetitions and anchors. Each choice is drawn from the field's draws.
/// </summary>
internal sealed class PatternParser
{
    private static readonly int LongestText = 10 * Repetition.Longest;

    private readonly PatternCursor cursor;
    private readonly IDraws draws;

    internal PatternParser(PatternCursor cursor, IDraws draws)
    {
        this.cursor = cursor;
        this.draws = draws;
    }

    /// <summary>The whole pattern; refused when it does not end where it should.</summary>
    internal IPatternNode Parse()
    {
        var pattern = Alternatives();
        // Stryker disable once Block,Statement : a sequence stops early only at an unmatched ')', which .NET refuses too, so PatternValues.Finds gives no value the same way
        if (!cursor.AtEnd())
        {
            throw new UnsupportedPatternException();
        }

        return pattern;
    }

    /// <summary>
    /// Writes the part, refused once the text is longer than an example needs (<c>10 * Repetition.Longest</c> characters):
    /// nested repetitions multiply.
    /// </summary>
    private static void WithinLongest(IPatternNode atom, StringBuilder text)
    {
        if (text.Length > LongestText)
        {
            throw new UnsupportedPatternException();
        }

        atom.Write(text);
    }

    private Node Alternatives()
    {
        var branches = new List<IPatternNode> { Sequence() };
        while (cursor.Skip('|'))
        {
            branches.Add(Sequence());
        }

        return new Node(text => draws.OneOf(branches).Write(text));
    }

    private Node Sequence()
    {
        var parts = new List<IPatternNode>();
        while (!cursor.AtEnd() && !cursor.At('|') && !cursor.At(')'))
        {
            parts.Add(Repeated(Atom()));
        }

        return new Node(text => parts.ForEach(part => part.Write(text)));
    }

    private Node Atom()
    {
        var character = cursor.Next();
        return character switch
        {
            '(' => Group(),
            '[' => OneOf(CharacterClass.Read(cursor)),
            '.' => OneOf(PatternEscapes.Alphanumeric),
            '\\' => Escaped(),
            '^' or '$' => new Node(_ => { }),
            '{' or ')' => throw new UnsupportedPatternException(),
            _ when Quantifier(character) => throw new UnsupportedPatternException(),
            _ => new Node(text => text.Append(character)),
        };
    }

    /// <summary>A quantifier read where an atom should be: at the start of a sequence or after another quantifier.</summary>
    // Stryker disable once Logical : read as a literal instead, such a quantifier has nothing to repeat, which .NET refuses too, so PatternValues.Finds gives no value the same way
    private static bool Quantifier(char character) => character is '*' or '+' or '?';

    /// <summary>
    /// A group whose opening parenthesis was just read; of the <c>(?</c> groups, only <c>(?:)</c> and the atomic
    /// <c>(?&gt;)</c>, which write what their content writes.
    /// </summary>
    private Node Group()
    {
        // Stryker disable once Block,Statement : without the throw, Atom reads the '?' that follows and refuses the pattern the same way
        if (cursor.At('?') && !cursor.Skip("?:") && !cursor.Skip("?>"))
        {
            throw new UnsupportedPatternException();
        }

        var inside = Alternatives();
        cursor.Expect(')');
        return inside;
    }

    private Node Escaped()
    {
        var escaped = cursor.Next();
        var choices = PatternEscapes.Predefined(escaped);
        return choices is not null ? OneOf(choices) : Literal(PatternEscapes.Literal(escaped));
    }

    private IPatternNode Repeated(IPatternNode atom)
    {
        var repetition = Repetition.Read(cursor);
        return repetition is null ? atom : new Node(text => Repeat(atom, repetition, text));
    }

    private void Repeat(IPatternNode atom, Repetition repetition, StringBuilder text)
    {
        foreach (var time in Enumerable.Range(0, repetition.Count(draws)))
        {
            WithinLongest(atom, text);
        }
    }

    private static Node Literal(char literal) => new(text => text.Append(literal));

    private Node OneOf(string choices) =>
        choices.Length == 0 ? throw new UnsupportedPatternException() : new Node(text => text.Append(choices[draws.Below(choices.Length)]));

    /// <summary>A part of a pattern made of what it writes.</summary>
    private sealed class Node(Action<StringBuilder> writing) : IPatternNode
    {
        public void Write(StringBuilder text) => writing(text);
    }
}
