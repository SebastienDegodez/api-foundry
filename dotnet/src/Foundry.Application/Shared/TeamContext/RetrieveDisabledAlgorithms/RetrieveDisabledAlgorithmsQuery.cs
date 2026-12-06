using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.TeamContext;

/// <summary>Published query: the algorithms the team space switched off in its <c>config.yaml</c> (E1.12, E5.3).</summary>
public sealed record RetrieveDisabledAlgorithmsQuery(TeamSpaceId TeamSpaceId);
