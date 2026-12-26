using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ReadPartnerMocksQuery"/> (FR-604), for an internal person alone: how the mock of each partner company
/// stands for the API, derived at each reading from what was decided, what was last written for the company and what Microcks
/// serves (<see cref="DecidedMock"/>). An API the caller does not see, private to another team (A5.2) or absent, has none.
/// </summary>
public sealed class ReadPartnerMocksUseCase(
    IKeptCatalogueGateway catalogue, IPartnerMockStandingSources sources, IKeptPartnerDecisionsGateway journal, IPartnerCompaniesGateway companies, IUserAuthorization authorization)
{
    public async Task<PartnerMocksViewModel> HandleAsync(ReadPartnerMocksQuery query, CancellationToken cancellationToken)
    {
        authorization.RequireInternalUser();
        var api = query.Api;
        var seen = await SeenCatalogue.ReadAsync(catalogue, authorization.TeamSpaces(), cancellationToken);
        if (seen?.Entries.Named(api) is null)
        {
            return new(api, true, []);
        }

        seen.RequireOwned(api);
        var decisions = await journal.ReadAsync(cancellationToken);
        var masks = await journal.ReadMasksAsync(cancellationToken);
        var visibility = await sources.VisibilityOfAsync(api, cancellationToken);
        var decided = (await companies.ReadAsync(cancellationToken)).Select(company => company.Declared.Company)
            .Select(company => DecidedMock.Of(company, new PartnerOpening(api, company.Id), decisions, masks, visibility)).OfType<DecidedMock>().ToList();
        if (await sources.CurrentAsync(cancellationToken) is not { Name: var repository })
        {
            return new(api, true, [.. decided.Where(mock => mock.Open).Select(mock => mock.Standing(PartnerMockStanding.AwaitingRepository, null))]);
        }

        var served = decided.Count == 0 ? [] : await sources.ServedAsync([.. decided.Select(mock => mock.Name)], cancellationToken);
        List<PartnerMockViewModel> standings = [];
        foreach (var mock in decided)
        {
            var written = (await sources.MocksOfAsync(mock.Company.Id, cancellationToken))?.Of(api);
            standings.AddRange(mock.StandingNow(written, served) is { } now ? [now] : []);
        }

        var awaiting = standings.Any(mock => mock.Standing == PartnerMockStanding.Preparing) && await sources.HasWorkflowAsync(repository, cancellationToken) == false;
        return new(api, served is not null, awaiting ? [.. standings.Select(DecidedMock.AwaitingWorkflow)] : standings);
    }
}
