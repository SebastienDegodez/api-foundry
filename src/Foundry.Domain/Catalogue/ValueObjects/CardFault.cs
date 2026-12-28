namespace Foundry.Domain.Catalogue;

/// <summary>
/// What keeps the card of an agent from being published, for its team to correct: the place in the file, and what is expected there. The place is
/// the path of the field; for a file that is not JSON, the number of the line; empty for the whole file.
/// </summary>
public sealed record CardFault(string Place, CardExpectation Expected);

/// <summary>What Foundry expects at a place of the card of an agent.</summary>
public enum CardExpectation
{
    /// <summary>A file in JSON.</summary>
    Json,

    /// <summary>A file no longer than <see cref="RepositoryText.LongestKilobytes"/> kilobytes.</summary>
    ShorterFile,

    /// <summary>A text that is not blank.</summary>
    Text,

    /// <summary>An object, maybe empty.</summary>
    Structure,

    /// <summary>A list, maybe empty.</summary>
    List,

    /// <summary>A list with one element at least.</summary>
    FilledList,

    /// <summary>An identifier no other skill of the card has.</summary>
    UniqueIdentifier,

    /// <summary>The name of a means of authentication the card defines.</summary>
    DefinedScheme,
}
