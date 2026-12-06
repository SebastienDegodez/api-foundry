using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>Query: the values the team space observed in its traffic that it proposes to its dictionaries (E4.7).</summary>
public sealed record ListDictionaryProposalsQuery(TeamSpaceId TeamSpaceId);
