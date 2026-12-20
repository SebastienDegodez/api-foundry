using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>A line of the « Changements récents » panel for a divergence (EP-001-S21): the API it is of, and the divergence seen.</summary>
public sealed record RecentDivergence(ApiName Api, SeenDivergence Seen);
