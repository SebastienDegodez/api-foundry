using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Access;

/// <summary>
/// An entry of the journal of the team spaces this Foundry does not apply (A2.2): a step a later version adds, or a damaged line.
/// It still holds the identifier it names; none when not even that can be read.
/// </summary>
public sealed record UnappliedSpaceEntry(TeamSpaceId? Space);
