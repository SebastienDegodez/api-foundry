namespace Foundry.Domain.Design;

/// <summary>
/// One observed exchange for the field comparison: what it may reach and its comparison as a contract reads it, none when
/// the exchange cannot be read.
/// </summary>
public sealed record FlowCall(ExchangeReach Reach, ComparedCall? Compared);
