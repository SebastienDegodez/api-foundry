namespace Foundry.Application.Design;

/// <summary>
/// Refusal of an Arazzo document Foundry cannot read (E3.8, §11 Données): too large, not YAML or JSON, not a mapping, too
/// deep, or failing the <c>arazzo-1.1</c> check. Names the document and its first findings.
/// </summary>
public sealed class ArazzoNotReadableException(string document, IReadOnlyList<string> findings) : Exception(Reason)
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "ArazzoNotReadable";

    public string Document { get; } = document;

    public IReadOnlyList<string> Findings { get; } = [.. findings];
}
