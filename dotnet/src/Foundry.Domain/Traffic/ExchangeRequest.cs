namespace Foundry.Domain.Traffic;

/// <summary>The request of an exchange: its line, its headers and its body.</summary>
public sealed record ExchangeRequest(RequestLine Line, HttpMessage Message);
