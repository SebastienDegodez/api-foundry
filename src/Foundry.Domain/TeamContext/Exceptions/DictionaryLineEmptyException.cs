using Foundry.Domain.TeamContext;

namespace Foundry.Domain.TeamContext;

/// <summary>
/// Refusal of a dictionary edited with a blank line (E5.3): names the dictionary and the line, counted from 1; the entry
/// point picks the message.
/// </summary>
public sealed class DictionaryLineEmptyException(DictionaryName name, int line) : Exception(Reason)
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "DictionaryLineEmpty";

    public DictionaryName Name { get; } = name;

    /// <summary>The number of the blank line, from 1.</summary>
    public int Line { get; } = line;
}
