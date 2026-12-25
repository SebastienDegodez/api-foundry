using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Access;

/// <summary>Query: the personal tokens created for this team space, by anyone (A6.4).</summary>
public sealed record ListSpaceTokensQuery(TeamSpaceId Space);
