using Foundry.Domain.TeamContext;

namespace Foundry.Domain.TeamContext;

/// <summary>
/// Refusal of a file of <c>.foundry/memory/</c> a generation cannot read (E4.2, PRD §10): one YAML key, the field, holding
/// a list of values, as a YAML dictionary. Names the file.
/// </summary>
public sealed class MemoryFileNotReadableException(DictionaryName name) : Exception(Reason)
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "MemoryFileNotReadable";

    /// <summary>The file that cannot be read.</summary>
    public DictionaryName Name { get; } = name;
}
