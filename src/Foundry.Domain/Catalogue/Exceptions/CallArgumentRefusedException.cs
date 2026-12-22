namespace Foundry.Domain.Catalogue;

/// <summary>Refusal: what a person typed does not make a request of the operation (FR-501); nothing is sent.</summary>
public sealed class CallArgumentRefusedException(CallArgumentFlaw flaw, string argument, string expected = "") : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message of the flaw.</summary>
    public const string Reason = "CallArgumentRefused";

    private readonly RefusedArgument refused = new(flaw, argument);

    public CallArgumentFlaw Flaw => refused.Flaw;

    /// <summary>The argument refused, as it is typed: <c>--amount</c>, <c>&lt;paymentId&gt;</c>.</summary>
    public string Argument => refused.Argument;

    /// <summary>What the contract expects in its place: a kind, a bound, the values it lists; empty when the flaw says it all.</summary>
    public string Expected { get; } = expected;

    private sealed record RefusedArgument(CallArgumentFlaw Flaw, string Argument);
}

/// <summary>What is wrong with an argument.</summary>
public enum CallArgumentFlaw
{
    /// <summary>The contract requires it.</summary>
    Missing,

    /// <summary>A value more than the path takes.</summary>
    Unexpected,

    /// <summary>A field the contract does not declare.</summary>
    Unknown,

    /// <summary>A cookie, or a header of the connection, required or given: no request to a mock carries it.</summary>
    NeverSent,

    /// <summary>A field given twice that takes one value.</summary>
    Repeated,

    /// <summary>Not of the kind the contract declares.</summary>
    NotOfKind,

    /// <summary>Not one of the values the contract lists.</summary>
    NotListed,

    /// <summary>Under the minimum of the contract.</summary>
    TooLow,

    /// <summary>Over the maximum of the contract.</summary>
    TooHigh,

    /// <summary>What no address nor header can carry.</summary>
    NotSendable,
}
