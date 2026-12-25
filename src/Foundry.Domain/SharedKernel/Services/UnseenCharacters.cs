using System.Globalization;
using System.Text;

namespace Foundry.Domain.SharedKernel;

/// <summary>The characters nobody sees in a name: a control, a line break, a change of the way it is read (bidirectional, zero width).</summary>
public static class UnseenCharacters
{
    public static bool IsIn(string text) => text.EnumerateRunes().Any(IsUnseen);

    private static bool IsUnseen(Rune character) => Rune.GetUnicodeCategory(character) is
        UnicodeCategory.Control or UnicodeCategory.Format or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator;
}
