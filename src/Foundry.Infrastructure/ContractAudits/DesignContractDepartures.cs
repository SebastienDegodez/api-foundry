using Foundry.Application.ContractAudits.Published;
using Foundry.Application.ContractAudits;
using Foundry.Application.Design;
using Foundry.Application.Design.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.ContractAudits;

/// <summary>
/// Contract governance's port <see cref="IContractDepartures"/> answered by Test design's published query
/// <see cref="IDesignContractDepartures"/> (§11 Isolation): what the contract of an API departs from in its traffic,
/// translated from its plain record (<see cref="PublishedContractDepartures"/>) into Contract governance's own
/// <see cref="ContractDepartures"/>. The refusal of Test design is translated into Contract governance's own exception.
/// </summary>
internal sealed class DesignContractDepartures(IDesignContractDepartures departures) : IContractDepartures
{
    public async ValueTask<ContractDepartures> OfAsync(TeamSpaceId teamSpaceId, ApiIdentity api, CancellationToken cancellationToken)
    {
        try
        {
            return Translated(await departures.RetrieveAsync(new RetrieveContractDeparturesQuery(teamSpaceId, api), cancellationToken));
        }
        catch (DivergenceNotFoundException notFound)
        {
            throw new ContractDeparturesNotFoundException(notFound.Divergence, notFound);
        }
    }

    private static ContractDepartures Translated(PublishedContractDepartures published) =>
        new(
            published.Source,
            published.Artifact,
            [.. published.Departures.Select(departure => new ContractDepartures.Departure(
                departure.Operation, departure.Part, departure.Location, departure.Field, departure.Rule, departure.Values))],
            Additions(published.Added.Added),
            Additions(published.Added.AwaitingPattern));

    private static ValueList<ContractDepartures.Addition> Additions(IEnumerable<PublishedContractDepartures.AdditionView> views) =>
        [.. views.Select(view => new ContractDepartures.Addition(view.Method, view.Pattern, view.Parameters, view.Response))];
}
