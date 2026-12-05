namespace Foundry.Domain.SharedKernel;

/// <summary>The characters from <c>first</c> to <c>last</c>, both included, of a character class (<c>a-z</c>).</summary>
internal sealed record GlobCharacterRange
{
    /// <summary>The reason given when a range goes down.</summary>
    public const string GoesDown = "character-range-goes-down";

    public GlobCharacterRange(char first, char last)
    {
        First = first;
        Last = first > last ? throw new ArgumentException(GoesDown) : last;
    }

    public char First { get; }

    public char Last { get; }

    public bool Holds(char character) => First <= character && character <= Last;
}
