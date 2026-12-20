namespace Foundry.Domain.Catalogue;

/// <summary>
/// A contract / traffic divergence of an API that no team accepted (FR-102, EP-001-S21): where the traffic showed it and
/// what it is, and when a pass of the catalogue first saw it in the window of traffic it read, the start of that hour.
/// Names only, never a value of the traffic.
/// </summary>
public sealed record SeenDivergence(DivergenceSighting Sighting, DateTimeOffset SeenAt);
