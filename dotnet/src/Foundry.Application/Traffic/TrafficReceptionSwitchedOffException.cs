using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Traffic;

/// <summary>
/// Refusal: the team space switched its reception off (E2.5). Its payload is not parsed and nothing of it is kept. Its
/// <see cref="RetryAfter"/>, an hour, is past the five minutes a Collector retries by default, so that it drops the
/// export rather than resend it.
/// </summary>
public sealed class TrafficReceptionSwitchedOffException(TeamSpaceId teamSpaceId) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "TrafficReceptionSwitchedOff";

    public TeamSpaceId TeamSpaceId { get; } = teamSpaceId;

    /// <summary>How long the sender waits before it retries.</summary>
    public static TimeSpan RetryAfter { get; } = TimeSpan.FromHours(1);
}
