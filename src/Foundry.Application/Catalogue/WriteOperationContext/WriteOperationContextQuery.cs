using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Query: the context of an operation for an agent, in Markdown (FR-201, NFR-05): the page of the operation, as
/// <see cref="ReadApiOperationUseCase"/> just answered it to the entry point, written in a language, with its channel for
/// an Events API, as <see cref="ReadEventChannelUseCase"/> answered it. The page is the only
/// projection; this query reads nothing else.
/// </summary>
public sealed record WriteOperationContextQuery(ApiOperationViewModel Page, Language Language)
{
    /// <summary>The channel of an operation of an Events API, written in place of a request and its responses; none for another protocol.</summary>
    public EventChannelViewModel? Channel { get; init; }

    /// <summary>
    /// What the schema of a GraphQL API says of the operation, and its mock, as <see cref="ReadGraphQlOperationUseCase"/> answered them, written in
    /// place of a request and its responses; none for another protocol.
    /// </summary>
    public GraphQlOperationViewModel? GraphQl { get; init; }

    /// <summary>
    /// What the contract of a gRPC service says of the method, its mock and where it answers, as <see cref="ReadGrpcMethodUseCase"/> answered them, written in
    /// place of a request and its responses; none for another protocol.
    /// </summary>
    public GrpcMethodViewModel? Grpc { get; init; }
}
