namespace Foundry.Domain.Catalogue;

/// <summary>The replay pull request of a version proposed (FR-302): its address on the forge, and when the pass opened it.</summary>
public sealed record ReplayOpening(Uri Address, DateTimeOffset OpenedAt);
