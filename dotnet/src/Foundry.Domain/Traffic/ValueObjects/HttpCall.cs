namespace Foundry.Domain.Traffic;

/// <summary>One HTTP call: its request and the response the service gave (E2.7).</summary>
public sealed record HttpCall(ExchangeRequest Request, ExchangeResponse Response);
