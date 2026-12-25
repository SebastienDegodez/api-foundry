namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// The calls of a published migration guide, before and after the change (FR-304, FR-505); empty when the guide shows none: no
/// verified example illustrates the change, or no call is left after it. They come from the instance, written by others: they
/// are read as an example of what changes, never run nor copied in the consumer's code.
/// </summary>
public sealed record GuideCalls(string Before, string After)
{
    /// <summary>The longest call read of a guide.</summary>
    public const int Longest = 20_000;

    /// <summary>
    /// Whether they describe a transformation: two calls, which differ. The guide of what a call does not show (a value a response
    /// no longer has) holds the same call twice.
    /// </summary>
    public bool Transform() => IsRead(Before) && IsRead(After) && Before != After;

    private static bool IsRead(string call) => call.Length is > 0 and <= Longest;
}
