using Foundry.Application.ContractAudits;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ReadApiOperationQuery"/> (FR-103, FR-105, NFR-03): the page of an API and of one of its operations,
/// read in what the last pass of the projection kept (<see cref="IKeptCatalogueGateway"/>,
/// <see cref="IKeptApiOperationsGateway"/>), never in Microcks: its card, the address of its mock (<see cref="MockAddress"/>)
/// in the Microcks at <c>mocks</c>, the address the browser reaches (none when Foundry knows none), dated by the last pass
/// and stale strictly beyond the threshold of the instance, as the catalogue; the page of an operation shows the examples a merged pull request delivered for it, those a
/// person reviewed, then apart those the team's rule accepted (EP-001-S07), and the card and the page of an operation the
/// traffic the last pass counted of them, dated and stale as the page (EP-001-S11). The page of an operation offers its
/// trial on the mock of its API (EP-001-S08): one target, the address of the mock, and the examples a person reviewed whose
/// request the last pass kept, each with its request, read only; no trial when Foundry knows no Microcks. Refused with
/// <see cref="ApiNotInCatalogueException"/> for an API the catalogue does not hold, and with
/// <see cref="OperationNotFoundException"/> for an operation the version in force does not hold.
/// </summary>
public sealed class ReadApiOperationUseCase(
    IKeptCatalogueGateway catalogue,
    IKeptApiOperationsGateway operations,
    StalenessThreshold threshold,
    Uri? mocks,
    TimeProvider clock)
{
    public async Task<ApiOperationViewModel> HandleAsync(ReadApiOperationQuery query, CancellationToken cancellationToken)
    {
        var last = await catalogue.ReadAsync(cancellationToken);
        var entry = last?.Entries.Named(query.Api) ?? throw new ApiNotInCatalogueException(query.Api);
        var described = (await operations.ReadAsync(entry.Api.Identity, cancellationToken))?.Operations ?? [];
        var traffic = await operations.TrafficOfAsync(entry.Api.Identity, cancellationToken);
        var now = clock.GetUtcNow();
        var asked = query.Operation is { } name ? Asked(described, query, name, entry.Examples) : null;
        var verification = last.VerificationAt(now);
        var mock = mocks is null ? null : MockAddress.Of(mocks, entry.Api.Identity);
        return new ApiOperationViewModel(
            entry.Api.Identity,
            entry.Import.Owner,
            mock?.Value,
            verification.At,
            verification.IsStaleUnder(threshold),
            [.. described.Select(operation => new OperationSummaryViewModel(operation.Name, operation.Key, operation.Group))],
            asked is null ? null : asked with
            {
                Traffic = TrafficOf(traffic, asked.Key, now),
                Trial = mock is null ? null : OperationTrialViewModel.Of(
                    mock, TryableExamples.Of(entry.Examples, await operations.RequestsOfAsync(entry.Api.Identity, cancellationToken), new OperationKey(asked.Key))),
            })
        {
            Traffic = traffic is null ? null : ApiTrafficViewModel.Of(traffic, now, threshold),
        };
    }

    private static OperationPageViewModel Asked(IReadOnlyList<CatalogueOperation> described, ReadApiOperationQuery query, string name, ApiExamples examples) =>
        described.FirstOrDefault(operation => operation.Name == name) is { } operation
            ? new OperationPageViewModel(operation.Name, operation.Key, operation.Group, operation.Fields)
            {
                Examples = OperationExamplesViewModel.Of(examples, new OperationKey(operation.Key)),
            }
            : throw new OperationNotFoundException(query.Api, name);

    /// <summary>The traffic counted of the operation of that key; none while the last pass kept no count of it.</summary>
    private OperationTrafficViewModel? TrafficOf(OperationsTraffic? traffic, string key, DateTimeOffset now) =>
        traffic?.Of(key) is { } counted ? OperationTrafficViewModel.Of(counted, traffic.CountedAt, now, threshold) : null;
}
