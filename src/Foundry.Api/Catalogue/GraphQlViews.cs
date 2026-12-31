using Foundry.Application.Catalogue;

namespace Foundry.Api.Catalogue;

/// <summary>
/// The operations of a GraphQL API as JSON (FR-101): the API and its version, what Foundry could read of its schema (<c>reading</c>), each
/// query and mutation Microcks serves with its description, <c>null</c> when the schema gives none, and the names of the subscriptions, which
/// Microcks does not simulate.
/// </summary>
internal sealed record GraphQlOperationsView(
    string Api, string Version, GraphQlReading Reading, IReadOnlyList<GraphQlOperationLineViewModel> Operations, IReadOnlyList<string> Subscriptions)
{
    public static GraphQlOperationsView Of(GraphQlOperationsViewModel page) =>
        new(page.Api.Name.Value, page.Api.Version.Value, page.Reading, page.Operations, page.Subscriptions);
}

/// <summary>
/// The page of a query or of a mutation of a GraphQL API as JSON (FR-101, FR-103, FR-105): the API and its version, the operation, what
/// Foundry could read of it, its detail (<c>null</c> unless it is read), its examples with what its mock answers (FR-104, <c>null</c> when the last pass kept
/// nothing of them) and its address in the console of Microcks.
/// </summary>
internal sealed record GraphQlOperationView(
    string Api, string Version, string Operation, GraphQlReading Reading, GraphQlOperationDetailViewModel? Detail, GraphQlMockViewModel? Mock, string? MicrocksUrl)
{
    public static GraphQlOperationView Of(GraphQlOperationViewModel page) =>
        new(page.Api.Name.Value, page.Api.Version.Value, page.Operation, page.Reading, page.Detail, page.Mock, page.MicrocksUrl);
}
