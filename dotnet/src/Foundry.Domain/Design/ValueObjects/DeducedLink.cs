namespace Foundry.Domain.Design;

/// <summary>
/// A link deduced from the <c>Location</c> header the traffic shows, and how many observed calls named its target (E3.4).
/// </summary>
public sealed record DeducedLink(ProducerLink Link, int Calls);
