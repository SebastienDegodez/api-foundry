using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// A version proposed that Microcks holds, so available on its mock (FR-305): the version, and since when, the date of the
/// first pass of the projection that saw it.
/// </summary>
public sealed record MockAvailability(ApiIdentity Version, DateTimeOffset Since);
