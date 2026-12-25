using System.Globalization;
using System.Text;

namespace Foundry.Domain.SharedKernel;

/// <summary>The characters nobody sees in a name: a control, a line break, a change of the way it is read (bidirectional, zero width), a letter or a sign drawn as a blank.</summary>
public static class UnseenCharacters
{
    /// <summary>The fillers of Hangul, letters for Unicode, and the empty Braille pattern: each is drawn as a blank.</summary>
    private static readonly HashSet<int> Blanks = [0x115F, 0x1160, 0x3164, 0xFFA0, 0x2800];

    public static bool IsIn(string text) => text.EnumerateRunes().Any(IsUnseen);

    private static bool IsUnseen(Rune character) => Blanks.Contains(character.Value) || Rune.GetUnicodeCategory(character) is
        UnicodeCategory.Control or UnicodeCategory.Format or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator;
}
