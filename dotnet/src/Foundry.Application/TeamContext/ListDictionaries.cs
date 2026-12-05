using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamContext;

/// <summary>Query: the dictionaries of a team space.</summary>
public sealed record ListDictionaries(TeamSpaceId TeamSpaceId);
