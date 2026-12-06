namespace Foundry.Domain.Proposal;

/// <summary>
/// How many observed calls a review item stands for: the calls of the class <c>traffic.dedup v1</c> kept one
/// candidate of (E2.16), from 1.
/// </summary>
public sealed record RepresentedCalls(int Count)
{
    // Stryker disable once String : exception message, the API answers with the reason code (Sebastien, 2026-12-06)
    public int Count { get; } = Count < 1
        ? throw new ArgumentException("An item stands for at least one call: " + Count, nameof(Count))
        : Count;
}
