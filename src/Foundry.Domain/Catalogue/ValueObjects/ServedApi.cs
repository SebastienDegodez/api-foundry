using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>An API of the catalogue: its name and version as Microcks names them, and how it is served (FR-101).</summary>
public sealed record ServedApi(ApiIdentity Identity, ApiProtocol Protocol)
{
    /// <summary>
    /// Whether Microcks holds an OpenAPI contract of it: only a REST API, whose contract the audit, the traffic counts and
    /// the page of an operation read (FR-101, E1.11, EP-001-S16 Q1).
    /// </summary>
    public bool HasOpenApiContract() => Protocol == ApiProtocol.Rest;

    /// <summary>Whether Microcks serves it as an Events API, whose operations it names (EP-001-S24).</summary>
    public bool ServesEvents() => Protocol == ApiProtocol.Events;

    /// <summary>Whether Microcks serves it as a GraphQL API, whose queries and mutations it names.</summary>
    public bool ServesGraphQl() => Protocol == ApiProtocol.GraphQl;

    /// <summary>Whether Microcks serves it as a gRPC service, whose methods it names.</summary>
    public bool ServesGrpc() => Protocol == ApiProtocol.Grpc;

    /// <summary>Whether Microcks holds a contract of it that Foundry scores: an OpenAPI one, or an AsyncAPI one.</summary>
    public bool HasScorableContract() => HasOpenApiContract() || ServesEvents();

    internal ApiName Name() => Identity.Name;

    internal ApiVersion Version() => Identity.Version;
}
