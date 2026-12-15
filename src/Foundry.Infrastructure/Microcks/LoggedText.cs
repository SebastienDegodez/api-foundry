using Foundry.Application.Shared;

namespace Foundry.Infrastructure.Microcks;

/// <summary>
/// Text read from Microcks, made safe for one log line: a control character (a carriage return, a line feed, a tab, an
/// escape...) or a Unicode line or paragraph separator becomes <c>?</c>, so a name never forges a log line.
/// </summary>
internal static class LoggedText
{
    public static string Printable(string? text) => string.Concat((text ?? "null").Select(character => IsUnsafe(character) ? '?' : character));

    private static bool IsUnsafe(char character) =>
        character is < ' ' or (>= (char)0x7F and <= (char)0x9F) or (char)0x2028 or (char)0x2029;
}
