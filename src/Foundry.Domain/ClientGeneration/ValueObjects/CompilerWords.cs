using System.Text.RegularExpressions;

namespace Foundry.Domain.ClientGeneration;

/// <summary>What the compiler says of a line that does not compile, and the piece of code it says it of (<c>order.Amount</c>).</summary>
public sealed partial record CompilerWords(string Message, string Code)
{
    /// <summary>Whether the message names this identifier, as a whole word.</summary>
    internal bool Name(string identifier) => Words(Message).Contains(identifier);

    /// <summary>Whether the message or the piece of code names it.</summary>
    internal bool Hold(string identifier) => Name(identifier) || Words(Code).Contains(identifier);

    private static IEnumerable<string> Words(string text) => Word().Matches(text).Select(match => match.Value);

    [GeneratedRegex(@"\w+", RegexOptions.CultureInvariant)]
    private static partial Regex Word();
}
