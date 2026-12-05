namespace Foundry.Application.Traffic;

/// <summary>
/// An OTLP export holding more spans or attributes than its bytes allow (E2.1, §11 Innocuité): refused whole, never read
/// past its bound.
/// </summary>
public sealed class TracesTooLargeException(string what) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "TracesTooLarge";

    /// <summary>What there are too many of: <c>spans</c>, <c>attributes</c>.</summary>
    public string What { get; } = what;
}
