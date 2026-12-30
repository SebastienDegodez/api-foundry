using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Query: the context of an API for an agent, in Markdown (FR-201, NFR-03, NFR-05): its card in the catalogue and its page,
/// as <see cref="ReadCatalogueUseCase"/> and <see cref="ReadApiOperationUseCase"/> just answered them to the entry point,
/// written in a language. These documents are the only projection; this query reads nothing else.
/// </summary>
public sealed record WriteApiContextQuery(CatalogueViewModel Catalogue, ApiOperationViewModel Page, Language Language)
{
    /// <summary>The guides its owner team wrote, in the order of its page.</summary>
    public IReadOnlyList<GuideOutlineViewModel> Guides { get; init; } = [];

    /// <summary>The channel of each operation of an Events API, as <see cref="ListEventChannelsUseCase"/> answered them; none for another protocol.</summary>
    public IReadOnlyList<EventChannelViewModel> Channels { get; init; } = [];

    /// <summary>The queries and the mutations of a GraphQL API, as <see cref="ListGraphQlOperationsUseCase"/> answered them; none for another protocol.</summary>
    public GraphQlOperationsViewModel? GraphQl { get; init; }

    /// <summary>The methods of a gRPC service, as <see cref="ListGrpcMethodsUseCase"/> answered them; none for another protocol.</summary>
    public GrpcMethodsViewModel? Grpc { get; init; }
}
