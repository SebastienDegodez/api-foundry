namespace Foundry.Domain.Access;

/// <summary>A call made with a personal token, and when (NFR-A04): this one instant tells its minute, and the seconds to wait when that minute is full.</summary>
public sealed record TokenCall(TokenFingerprint Token, DateTimeOffset At);
