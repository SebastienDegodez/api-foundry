using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The breaking changes of an API as the document of a partner company holds them (FR-609): those of the comparisons the last
/// pass kept whose migration guide the owner team published, but those of what it masked, each version with the date until
/// which the version in force stays served. The texts of a guide that name a team, a service or a repository Foundry knows
/// are left out (<see cref="InternalNames"/>). Not a use case: a part of the pass of the partner views.
/// </summary>
internal static class OpenChanges
{
    internal static async Task<IReadOnlyList<PartnerVersionChanges>> OfAsync(
        IPartnerContentSources sources, InternalCatalogue kept, CatalogueEntry entry, MaskedDescription open, CancellationToken cancellationToken)
    {
        var api = entry.Api.Identity.Name;
        var reviews = await sources.GuideReviewsOfAsync(api, cancellationToken);
        var published = kept.Comparisons.Of(api).Select(comparison => (Comparison: comparison, Changes: reviews.PublishedFor(comparison).ToList()))
            .Where(version => version.Changes.Count > 0).ToList();
        if (published.Count == 0)
        {
            return [];
        }

        var internals = InternalNames.Of(await InternalNamesAsync(sources, kept, entry, cancellationToken), [api.Value, .. open.Names()]);
        var ends = await sources.ServiceEndsOfAsync(api, cancellationToken);
        return
        [
            .. published.Select(version => new PartnerVersionChanges(
                    new PartnerRelease(version.Comparison.Versions(), ends.Until(version.Comparison.Versions().Current)),
                    open.Shown(version.Changes, internals, entry.Examples).ToValueList()))
                .Where(version => version.Changes.Count > 0),
        ];
    }

    /// <summary>
    /// The teams that own an API of the catalogue, declare a service or subscribe to an API, the services declared and those
    /// seen calling this API, and the repositories of the contract and of the proposals of its versions.
    /// </summary>
    private static async Task<IEnumerable<string>> InternalNamesAsync(
        IPartnerContentSources sources, InternalCatalogue kept, CatalogueEntry entry, CancellationToken cancellationToken)
    {
        var declared = await sources.DeclaredServicesAsync(cancellationToken);
        var subscribed = await sources.SubscriptionsAsync(cancellationToken);
        var traffic = await sources.TrafficOfAsync(entry.Api.Identity, cancellationToken);
        IEnumerable<RepositoryName?> repositories = [entry.Import.Repository, .. kept.Comparisons.Of(entry.Api.Identity.Name).Select(comparison => comparison.PullRequest().Repository)];
        return
        [
            .. kept.Entries.SelectMany(owned => owned.Import.Owner.Teams).Select(team => team.Value),
            .. declared.Names(),
            .. subscribed.Select(subscription => subscription.Team.Value),
            .. (traffic?.Operations ?? []).SelectMany(operation => operation.Consumers).Select(consumer => consumer.Service),
            .. repositories.OfType<RepositoryName>().SelectMany(InternalNames.NamesOf),
        ];
    }
}
