namespace Foundry.Domain.Traffic;

/// <summary>The response of an exchange: its status code, its headers and its body.</summary>
public sealed record ExchangeResponse(StatusCode Status, HttpMessage Message);
