using Foundry.Application.Shared;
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
/// traffic the last pass counted of them, dated and stale as the page (EP-001-S11), none for an API that is not REST, whose traffic Foundry does not read; the page of an operation offers its trial
/// on the mock of its API, pre-filled by the reviewed examples whose request the last pass kept, none when Foundry knows no
/// address of Microcks (EP-001-S08). Refused with
/// <see cref="ApiNotInCatalogueException"/> for an API the catalogue does not hold, or that has no contract in force yet when
/// an operation is asked, and with <see cref="OperationNotFoundException"/>, which names the operations the API holds, for one
/// the version in force does not hold. The page of an API by tabs
/// (EP-001-S24) reads beside them how Microcks serves the API, the dated summary of its last audit, never its detail, its
/// contract / traffic divergences, dated, and those of each operation, and the examples delivered of each operation. Its
/// card names the bound repository that carries its contract, and the page of an operation the fields the version in force
/// added to its request, read in the merged comparison that delivered it (EP-001-S23). The page of an API no team owns gives its
/// four facts alone, and that of an operation of it is refused with <see cref="ApiWithoutOwnerException"/> (A4.2).
/// </summary>
public sealed class ReadApiOperationUseCase(
    IKeptCatalogueGateway catalogue,
    IKeptApiOperationsGateway operations,
    CatalogueFreshness freshness,
    Uri? mocks,
    IUserAuthorization authorization)
{
    private readonly StalenessThreshold threshold = freshness.Threshold;

    public async Task<ApiOperationViewModel> HandleAsync(ReadApiOperationQuery query, CancellationToken cancellationToken)
    {
        var last = await SeenCatalogue.ReadAsync(catalogue, authorization, cancellationToken);
        var entry = last?.Entries.Named(query.Api) is { } named && (query.Operation is null || named.Proposal is null)
            ? named
            : throw new ApiNotInCatalogueException(query.Api);
        if (query.Operation is null && entry.Import.Owner.IsCommon())
        {
            return FactsOf(entry);
        }

        last.RequireOwned(query.Api);

        var kept = await operations.ReadAsync(entry.Api.Identity, cancellationToken);
        var described = kept?.Operations ?? [];
        var traffic = entry.Api.HasOpenApiContract() ? await operations.TrafficOfAsync(entry.Api.Identity, cancellationToken) : null;
        var now = freshness.Clock.GetUtcNow();
        var asked = query.Operation is { } name ? await AskedAsync(entry, described, query, name, cancellationToken) : null;
        var verification = last.VerificationAt(now);
        return new ApiOperationViewModel(
            entry.Api.Identity,
            entry.Import.Owner,
            MockOf(entry)?.Value,
            verification.At,
            verification.IsStaleUnder(threshold),
            [.. described.Select(operation => new OperationOutlineViewModel(operation.Name, operation.Key, operation.Group, Signature(operation)))],
            asked is null ? null : asked with
            {
                Traffic = TrafficOf(traffic, asked.Key, now),
                Added = AddedFieldsViewModel.Of(last.Comparisons, entry.Api.Identity, asked.Key),
            })
        {
            Traffic = traffic is null ? null : ApiTrafficViewModel.Of(traffic, now, threshold),
            Protocol = entry.Api.Protocol.Name,
            ImportedAt = entry.Import.Date.At,
            Audit = CatalogueAuditViewModel.Of(entry.Audit),
            Divergences = ApiDivergencesViewModel.Of(entry.Divergences, described, now),
            Examples = [.. described.Select(operation => ApiOperationExamplesViewModel.Of(operation, entry.Examples)).Where(examples => examples.Any())],
            Repository = entry.Import.Repository?.Value,
            Downloadable = kept is not null && (entry.Api.HasOpenApiContract() || kept.EventContractHeld || kept.GraphQlSchemaHeld || kept.GrpcProtoHeld) && last.LastVersionInForceOf(query.Api) is not null,
        };
    }

    /// <summary>The page of an API no team owns: its name, its protocol, its version and its import date, nothing else (A4.2).</summary>
    private static ApiOperationViewModel FactsOf(CatalogueEntry entry) => new(entry.Api.Identity, entry.Import.Owner, null, null, false, [], null)
    {
        Protocol = entry.Api.Protocol.Name,
        ImportedAt = entry.Import.Date.At,
    };

    /// <summary>The fields of the request of an operation of the list: no type nor rule, which the page of the operation serves (FR-501).</summary>
    private static List<OperationFieldViewModel> Signature(CatalogueOperation operation) =>
        [.. operation.Fields.Select(field => new OperationFieldViewModel(field.Name, field.Place, field.Required))];

    /// <summary>
    /// The page of the operation of that name, its responses, its examples and its trial read with the requests the last pass kept of
    /// the examples of its API: only the page of an operation reads them.
    /// </summary>
    private async Task<OperationPageViewModel> AskedAsync(
        CatalogueEntry entry, IReadOnlyList<CatalogueOperation> described, ReadApiOperationQuery query, string name, CancellationToken cancellationToken)
    {
        var operation = described.FirstOrDefault(operation => operation.Name == name)
            ?? throw new OperationNotFoundException(query.Api, name) { Known = [.. described.Select(known => known.Name)] };
        var requests = await operations.ExampleRequestsOfAsync(entry.Api.Identity, cancellationToken);
        var examples = OperationExamplesViewModel.Of(entry.Examples, new OperationKey(operation.Key), requests);
        var console = mocks is null ? null : MicrocksPage.Of(mocks, entry.Api.Identity, new OperationKey(entry.Api.ServesGraphQl() ? GraphQlOperation.NameIn(operation.Key) : operation.Key));
        return new OperationPageViewModel(operation.Name, operation.Key, operation.Group, operation.Fields)
        {
            Description = operation.Description,
            Responses = operation.Responses,
            Answers = OperationAnswerViewModel.Of(operation, await operations.AnswersOfAsync(entry.Api.Identity, cancellationToken)),
            Security = operation.Security,
            SecurityOptional = operation.SecurityOptional,
            AwaitsMeanings = operation is { Responses: not null, MeaningsRead: false },
            Examples = console is null ? examples : examples.In(console),
            MicrocksUrl = console?.Value,
            Trial = entry.Api.HasOpenApiContract() && MockOf(entry) is { } mock ? Trial(entry, operation.Key, mock, requests) : null,
        };
    }

    /// <summary>The address that answers a call of the API; none when Foundry knows no Microcks, nor for an Events API, whose messages no address answers, nor for a gRPC service, which Microcks serves on a port of its own, given on the page of each method.</summary>
    private MockAddress? MockOf(CatalogueEntry entry)
    {
        if (mocks is null || entry.Api.ServesEvents() || entry.Api.ServesGrpc())
        {
            return null;
        }

        return entry.Api.ServesGraphQl() ? MockAddress.OfGraphQl(mocks, entry.Api.Identity) : MockAddress.Of(mocks, entry.Api.Identity);
    }

    /// <summary>
    /// The trial of the operation of that key on this mock of its API, pre-filled by
    /// the examples a person reviewed whose request the last pass kept (EP-001-S08).
    /// </summary>
    private static OperationTrialViewModel Trial(CatalogueEntry entry, string key, MockAddress mock, IReadOnlyList<ImportedExampleRequest> requests) =>
        OperationTrialViewModel.Of(
            mock, entry.Examples.TryableOf(new OperationKey(key), requests.Select(request => request.ExampleOf())), requests);

    /// <summary>The traffic counted of the operation of that key; none while the last pass kept no count of it.</summary>
    private OperationTrafficViewModel? TrafficOf(OperationsTraffic? traffic, string key, DateTimeOffset now) =>
        traffic?.Of(key) is { } counted ? OperationTrafficViewModel.Of(counted, traffic.CountedAt, now, threshold) : null;
}
