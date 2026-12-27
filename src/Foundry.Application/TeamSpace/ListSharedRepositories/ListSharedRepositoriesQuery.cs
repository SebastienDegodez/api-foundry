using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace;

/// <summary>Query: the repositories a team space just restored shares with others (A2.2, A2.8).</summary>
public sealed record ListSharedRepositoriesQuery(TeamSpaceId Space);
