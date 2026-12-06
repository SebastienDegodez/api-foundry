namespace Foundry.Domain.TeamContext;

/// <summary>
/// Refusal of an edit of a dictionary the team space does not have (E5.3, §11 Isolation): the same for a dictionary of
/// another team space, or a name that names no file; names the dictionary as it was asked for, the entry point picks the
/// message.
/// </summary>
public sealed class DictionaryNotFoundException(string name) : Exception(Reason)
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "DictionaryNotFound";

    /// <summary>The name asked for.</summary>
    public string Name { get; } = name;
}
