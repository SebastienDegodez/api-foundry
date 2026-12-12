namespace Foundry.Domain.Catalogue;

/// <summary>
/// What <c>diff.classifier v1</c> answered of the text in force and the text proposed (FR-301): their compatibility, or
/// <c>unavailable</c> when it could not compare them.
/// </summary>
public sealed record Classification(string Compatibility)
{
    private const string Unavailable = "unavailable";

    /// <summary>Whether the algorithm compared the two texts: otherwise nothing it found is kept, never guessed.</summary>
    public bool IsMade() => Compatibility != Unavailable;
}
