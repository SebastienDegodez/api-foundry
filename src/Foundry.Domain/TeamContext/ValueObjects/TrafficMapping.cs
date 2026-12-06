using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.TeamContext;

/// <summary>
/// One entry of the section <c>traffic</c> of a team's <c>.foundry/mappings.yaml</c> (PRD §10, §14): the service whose
/// flow it binds, as written, and the API, by its name and version, it binds it to.
/// </summary>
public sealed record TrafficMapping(string Service, ApiIdentity Api);
