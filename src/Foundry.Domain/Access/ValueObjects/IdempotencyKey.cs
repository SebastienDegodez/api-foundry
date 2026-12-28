namespace Foundry.Domain.Access;

/// <summary>The key a caller gives a creation so that asking for it again never makes it twice: 1 to 255 printable ASCII characters.</summary>
public sealed record IdempotencyKey
{
    /// <summary>The longest key.</summary>
    public const int Longest = 255;

    private IdempotencyKey(string value) => Value = value;

    public string Value { get; }

    /// <summary>The key this text writes; none when it is empty, too long, or holds a character nobody can read.</summary>
    public static IdempotencyKey? Read(string text) =>
        text.Length is > 0 and <= Longest && text.All(character => character is >= ' ' and <= '~') && !string.IsNullOrWhiteSpace(text) ? new(text) : null;
}
