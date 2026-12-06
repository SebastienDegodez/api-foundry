using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.TeamContext;

/// <summary>
/// Query of the open host service: how this team space links its Gherkin scenarios to operations (E1.3, PRD §14).
/// </summary>
public sealed record RetrieveGherkinMappingsQuery(TeamSpaceId TeamSpaceId);
