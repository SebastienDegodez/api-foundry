namespace Foundry.Domain.Design;

/// <summary>A value observed in traffic and the number of exchanges it was seen in.</summary>
public sealed record ObservedValueCount(TrafficValue Value, int Observations);
