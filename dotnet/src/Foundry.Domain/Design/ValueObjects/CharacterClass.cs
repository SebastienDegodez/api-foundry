using System.Text;

namespace Foundry.Domain.Design;

/// <summary>
/// The characters a class of a pattern allows (<c>[A-Z0-9_]</c>, <c>[^0-9]</c>): its members, ranges and escaped classes; a
/// negated class allows the letters and digits it does not name.
/// </summary>
internal sealed class CharacterClass
{
    private readonly PatternCursor cursor;
    private readonly StringBuilder members = new();

    private CharacterClass(PatternCursor cursor)
    {
        this.cursor = cursor;
    }

    /// <summary>The characters of the class whose opening bracket was just read.</summary>
    internal static string Read(PatternCursor cursor) => new CharacterClass(cursor).Choices();

    private static string AlphanumericExcept(string excluded) =>
        string.Concat(PatternEscapes.Alphanumeric.Where(character => !excluded.Contains(character, StringComparison.Ordinal)));

    private string Choices()
    {
        var negated = cursor.Skip('^');
        while (!cursor.Skip(']'))
        {
            Member();
        }

        return negated ? AlphanumericExcept(members.ToString()) : members.ToString();
    }

    /// <summary>One member, or a range from it to the next one.</summary>
    private void Member()
    {
        var first = Character();
        if (cursor.AtRangeDash())
        {
            cursor.Next();
            var last = Character();
            members.Append(string.Concat(Enumerable.Range(first, Math.Max(0, last - first + 1)).Select(member => (char)member)));
        }
    }

    /// <summary>One character, appended; an escaped class appends all its characters and gives its last.</summary>
    private char Character()
    {
        var character = cursor.Next();
        if (character != '\\')
        {
            members.Append(character);
            return character;
        }

        var escaped = cursor.Next();
        var appended = PatternEscapes.Predefined(escaped) ?? PatternEscapes.Literal(escaped).ToString();
        members.Append(appended);
        return appended[^1];
    }
}
