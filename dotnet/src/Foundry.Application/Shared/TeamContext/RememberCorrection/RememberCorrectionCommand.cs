using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.TeamContext;

/// <summary>
/// Published command: a person of the team space wrote this value, as JSON text, at this path of an item's example of this
/// proposal (E4.2, E5.1); the team memory learns it when it may, one confirmation per proposal.
/// </summary>
public sealed record RememberCorrectionCommand(TeamSpaceId TeamSpaceId, string Proposal, string Path, string Value, string Author);
