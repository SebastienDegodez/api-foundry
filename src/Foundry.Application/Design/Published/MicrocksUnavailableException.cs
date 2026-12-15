namespace Foundry.Application.Design.Published;

/// <summary>
/// Refusal: Microcks does not answer. The audit goes on with the other sources; the correction of a contract Microcks
/// holds stops, the contract being out of reach rather than gone.
/// </summary>
public sealed class MicrocksUnavailableException : Exception
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "MicrocksUnavailable";

    public MicrocksUnavailableException()
        : base(Reason)
    {
    }

    public MicrocksUnavailableException(Exception cause)
        : base(Reason, cause)
    {
    }
}
