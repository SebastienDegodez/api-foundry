namespace Foundry.Domain.ClientGeneration;

/// <summary>Who gave an SDK repository to Foundry, by the name of their identity, and when (EP-007).</summary>
public sealed record SdkGift(string Person, DateTimeOffset At);
