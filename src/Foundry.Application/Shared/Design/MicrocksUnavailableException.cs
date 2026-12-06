namespace Foundry.Application.Shared.Design;

/// <summary>Refusal: Microcks does not answer. The audit goes on with the other sources.</summary>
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
