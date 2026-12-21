using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// What the use cases that read the catalogue for a person read of the last pass (A5.2, NFR-A02): the catalogue as a person
/// of these teams sees it, the private APIs of other teams removed by the rule of the domain
/// (<see cref="InternalCatalogue.SeenBy"/>); none before the first pass. Takes its port as an argument. Read for a person, it
/// is read by an internal person alone: an identity of a partner company is refused, whatever groups it carries
/// (<see cref="IUserAuthorization.RequireInternalUser"/>, FR-603, NFR-07).
/// </summary>
internal static class SeenCatalogue
{
    internal static Task<InternalCatalogue?> ReadAsync(IKeptCatalogueGateway catalogue, IUserAuthorization person, CancellationToken cancellationToken)
    {
        person.RequireInternalUser();
        return ReadAsync(catalogue, person.TeamSpaces(), cancellationToken);
    }

    internal static async Task<InternalCatalogue?> ReadAsync(IKeptCatalogueGateway catalogue, IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken) =>
        await catalogue.ReadAsync(cancellationToken) is { } kept
            ? kept.SeenBy(teams, await catalogue.PrivateApisAsync(cancellationToken))
            : null;
}
