namespace Foundry.Application.Design;

/// <summary>
/// Stands in, in Test design, for Team context's DictionaryNotReadableException.
/// Refusal: a dictionary of the team space cannot be read (E1.1, E2.8). The adapter that reads the dictionaries through Team
/// context translates its refusal into this one, so that Test design catches only its own; the entry point picks the message.
/// </summary>
public sealed class TeamDictionaryNotReadableException : Exception
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "DictionaryNotReadable";

    public TeamDictionaryNotReadableException(string dictionary, Exception cause)
        : base(Reason, cause) => Dictionary = dictionary;

    /// <summary>The file of the dictionary.</summary>
    public string Dictionary { get; }
}
