using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ReadConsumerNoticesQuery"/> (FR-303, Q3): the notices kept for the team space, the most recent first, but
/// those about an API no team owns now: they name its operations, which nobody reads until a team owns it (A4.2). Reading never
/// reads the traffic nor another team space.
/// </summary>
public sealed class ReadConsumerNoticesUseCase(IKeptConsumerNoticesGateway notices, IKeptCatalogueGateway catalogue)
{
    public async Task<ConsumerNoticesViewModel> HandleAsync(ReadConsumerNoticesQuery query, CancellationToken cancellationToken)
    {
        var unowned = ((await catalogue.ReadAsync(cancellationToken))?.Entries ?? CatalogueEntries.None).Unowned();
        var kept = (await notices.NoticesOfAsync(query.TeamSpace, cancellationToken)).MostRecentFirst().Where(notice => !unowned.Contains(notice.Heading.Version.Proposal.Api));
        return new([.. kept.Select(notice => ConsumerNoticeViewModel.Of(notice, query.TeamSpace))]);
    }
}
