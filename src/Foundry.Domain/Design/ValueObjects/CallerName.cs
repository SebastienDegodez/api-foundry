namespace Foundry.Domain.Design;

/// <summary>
/// The name of the service that called an operation, as the reception of the traffic named it: the <c>service.name</c> of
/// its client span, or its <c>Foundry-Caller</c> header (FR-303). Untrusted text (§11 Données): a name blank or longer than
/// <see cref="Longest"/> characters reads as absent, never cut.
/// </summary>
public sealed record CallerName
{
    /// <summary>The reason given when the name is blank or too long.</summary>
    public const string OutOfBounds = "caller-name-holds-1-to-255-characters";

    internal const int Longest = 255;

    public CallerName(string value)
    {
        var name = value.Trim();
        Value = IsName(name) ? name : throw new ArgumentException(OutOfBounds, nameof(value));
    }

    public string Value { get; }

    /// <summary>The caller of that text, none when there is none, or when it is blank or too long.</summary>
    public static CallerName? Read(string? text) => text is not null && IsName(text.Trim()) ? new CallerName(text) : null;

    private static bool IsName(string name) => name.Length is > 0 and <= Longest;
}
