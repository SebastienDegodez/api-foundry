namespace Foundry.Application.Traffic;

/// <summary>
/// An export without a team token, or whose token designates no team space: nothing of it is read nor kept (E2.7, §11
/// Isolation).
/// </summary>
public sealed class TrafficTokenRefusedException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "TrafficTokenRefused";
}
