using Foundry.Domain.TeamContext;

namespace Foundry.Domain.TeamContext;

/// <summary>
/// Refusal of a team dictionary that names no field, holds no value or has another shape than one CSV column or one YAML
/// key holding a list (E1.1): names the file; the entry point picks the message.
/// </summary>
public sealed class DictionaryNotReadableException(DictionaryName name) : Exception(Reason)
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "DictionaryNotReadable";

    /// <summary>The file of the dictionary.</summary>
    public DictionaryName Name { get; } = name;
}
