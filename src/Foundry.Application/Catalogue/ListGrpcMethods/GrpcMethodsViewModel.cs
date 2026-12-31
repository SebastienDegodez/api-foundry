using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The methods of a gRPC service as the last pass kept them: what Foundry could read of its contract, what the contract says of the service,
/// each method Microcks serves, and the files its <c>.proto</c> file imports, directly or through another, which its download does not hold.
/// </summary>
public sealed record GrpcMethodsViewModel(ApiIdentity Api, GrpcReading Reading, string? Description, bool Deprecated, IReadOnlyList<GrpcMethodLineViewModel> Methods)
{
    public IReadOnlyList<string> Imports { get; init; } = [];
}

/// <summary>
/// A method Microcks serves, as the page of the service names it: what the contract says of it, none when it says nothing, and which messages
/// come in a stream, none when the contract does not describe the method.
/// </summary>
public sealed record GrpcMethodLineViewModel(string Method, string? Description, bool Deprecated, GrpcStreamsViewModel? Streams)
{
    internal static GrpcMethodLineViewModel Of(string name, CatalogueGrpcMethod? described) => new(
        name, described?.Description, described?.Deprecated is true, described is null ? null : new GrpcStreamsViewModel(described.SentInStream, described.ReceivedInStream));
}

/// <summary>Whether the messages sent, and those received, come in a stream.</summary>
public sealed record GrpcStreamsViewModel(bool Sent, bool Received);
