using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>A service a team space declares as its own in its <c>.foundry/</c> folder (FR-303, Q1).</summary>
public sealed record ServiceDeclaration(ServiceName Service, TeamSpaceId Team);
