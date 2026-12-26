using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue.Published;

/// <summary>
/// Published query interface of the catalogue (EP-007, P4.10): the team that owns an API among the teams of a person, and the
/// contract in force of that API as the catalogue serves it, whose only server is the mock of the API, so that another
/// context initialises the SDK of an API with what its owner team reads, no more. Implemented by <c>OwnedContracts</c> of the
/// catalogue.
/// </summary>
public interface IOwnedContracts
{
    /// <summary>The first team owning the API that is among <paramref name="teams"/>; none for an API the catalogue does not hold, one without owner, an unknown owner, or no team among them.</summary>
    Task<TeamSpaceId?> OwnerTeamOfAsync(ApiName api, IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken);

    /// <summary>
    /// The contract in force of the API as the catalogue serves it to a person of these teams, pointed at its mock; refused
    /// with <see cref="NoContractInForceException"/> for an API the catalogue does not hold or whose contract is only
    /// proposed, and with <see cref="ContractInForceUnreadableException"/> when Foundry knows no address of Microcks or
    /// Microcks holds no text of it. Never a version only proposed: Microcks may hold one for the replays of its pull request (FR-302).
    /// </summary>
    Task<ContractInForce> ContractInForceAsync(ApiName api, IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken);
}

/// <summary>The contract in force of an API: its name and version, and its text whose only server is the mock of the API.</summary>
public sealed record ContractInForce(ApiIdentity Api, string Content);
