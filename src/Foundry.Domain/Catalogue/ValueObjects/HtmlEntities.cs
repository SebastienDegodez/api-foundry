using System.Globalization;
using System.Text;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The characters a text of a contract writes as HTML entities (FR-602): by their number, <c>&amp;#46;</c> and
/// <c>&amp;#x2E;</c>, and by name those that a name or a path is written with. Any other stays as it is written, since an
/// ampersand in a prose starts none.
/// </summary>
internal static class HtmlEntities
{
    internal static string Decoded(string text)
    {
        var pieces = text.Split('&');
        return string.Concat([pieces[0], .. pieces.Skip(1).Select(DecodedPiece)]);
    }

    /// <summary>What follows an ampersand: an entity then the rest, or a prose.</summary>
    private static string DecodedPiece(string piece)
    {
        var end = piece.IndexOf(';', StringComparison.Ordinal);
        return end >= 0 && CharacterOf(piece[..end]) is { } character ? character + piece[(end + 1)..] : "&" + piece;
    }

    private static string? CharacterOf(string entity) => entity switch
    {
        ['#', 'x' or 'X', .. var number] => Numbered(number, NumberStyles.AllowHexSpecifier),
        ['#', .. var number] => Numbered(number, NumberStyles.None),
        "nbsp" => " ",
        "period" => ".",
        "lowbar" => "_",
        "hyphen" or "dash" => "-",
        "sol" => "/",
        "colon" => ":",
        "lt" => "<",
        "gt" => ">",
        "lcub" or "lbrace" => "{",
        "rcub" or "rbrace" => "}",
        _ => null,
    };

    private static string? Numbered(string number, NumberStyles style) =>
        int.TryParse(number, style, CultureInfo.InvariantCulture, out var code) && Rune.IsValid(code) ? char.ConvertFromUtf32(code) : null;
}
