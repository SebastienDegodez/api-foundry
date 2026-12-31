using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// What the use cases that read the catalogue for a person read of the last pass (A5.2, NFR-A02): the catalogue as a person
/// of these teams sees it, the private APIs of other teams removed by the rule of the domain
/// (<see cref="InternalCatalogue.SeenBy"/>), those no team owns with their four facts alone
/// (<see cref="InternalCatalogue.WithoutDetailOfTheUnowned"/>, A4.2); none before the first pass. Takes its port as an argument. Read for a person, it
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
            ? await SeenAsync(kept, catalogue, teams, cancellationToken)
            : null;

    /// <summary>What a person of these teams sees of this catalogue.</summary>
    internal static async Task<InternalCatalogue> SeenAsync(
        InternalCatalogue kept, IKeptCatalogueGateway catalogue, IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken) =>
        kept.SeenBy(teams, await catalogue.PrivateApisAsync(cancellationToken)).WithoutDetailOfTheUnowned();

    /// <summary>Refuses, with <see cref="ApiNotInCatalogueException"/>, an API the person does not see: private to another team, absent, or before the first pass.</summary>
    internal static void RequireSeen(this InternalCatalogue? seen, ApiName api)
    {
        if (seen?.Entries.Named(api) is null)
        {
            throw new ApiNotInCatalogueException(api);
        }
    }

    /// <summary>Refuses, with <see cref="ApiWithoutOwnerException"/>, the detail or a decision about an API no team owns (A4.2); an API not seen is left to the use case.</summary>
    internal static void RequireOwned(this InternalCatalogue? seen, ApiName api) => seen?.Entries.Named(api)?.Import.Owner.RequireOneOf(api);
}
