namespace Foundry.Infrastructure.Http;

/// <summary>An answer of Microcks or of a forge, whose content Foundry does not choose.</summary>
internal static class OutsideAnswer
{
    /// <summary>The most bytes read of one. The contract of the HTTP API tells it as the longest text Foundry gives of what others wrote.</summary>
    public const int Longest = 20_000_000;

    /// <summary>The most bytes read of the list of the files of a repository, which a forge that gives it in one answer makes long: no text of it is.</summary>
    public const int LongestListing = 10 * Longest;
}
