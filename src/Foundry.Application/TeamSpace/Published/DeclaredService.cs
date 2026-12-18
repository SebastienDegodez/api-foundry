using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace.Published;

/// <summary>A service a team space declares as its own in its <c>.foundry/services.yaml</c> (FR-303, Q1): its name and the team space.</summary>
public sealed record DeclaredService(string Service, TeamSpaceId TeamSpace);
