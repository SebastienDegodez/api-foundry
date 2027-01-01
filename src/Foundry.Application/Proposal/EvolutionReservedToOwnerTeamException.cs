namespace Foundry.Application.Proposal;

/// <summary>
/// Refusal: no evolution of this identifier is proposed for an API the team space owns. The same answer whether it exists for another team or
/// not at all: it tells nothing of the others (NFR-02).
/// </summary>
public sealed class EvolutionReservedToOwnerTeamException() : Exception(Reason)
{
    public const string Reason = "EvolutionReservedToOwnerTeam";
}
