namespace Foundry.Domain.Traffic;

/// <summary>A team token that cannot designate a team space: shorter than 16 characters or holding a space (E2.7).</summary>
public sealed class TrafficTokenInvalidException() : ArgumentException(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "TrafficTokenInvalid";
}
