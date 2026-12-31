using Foundry.Application.Catalogue;

namespace Foundry.Api.Catalogue;

/// <summary>
/// The methods of a gRPC service as JSON (FR-101): the API and its version, what Foundry could read of its contract (<c>reading</c>), what the
/// contract says of the service, each method Microcks serves with its description, <c>null</c> when the contract gives none, and the direction
/// of its streams, <c>null</c> when the contract does not describe it, and the files the <c>.proto</c> file imports, directly or through another, which its download does not hold.
/// </summary>
internal sealed record GrpcMethodsView(
    string Api, string Version, GrpcReading Reading, string? Description, bool Deprecated, IReadOnlyList<GrpcMethodLineViewModel> Methods, IReadOnlyList<string> Imports)
{
    public static GrpcMethodsView Of(GrpcMethodsViewModel page) =>
        new(page.Api.Name.Value, page.Api.Version.Value, page.Reading, page.Description, page.Deprecated, page.Methods, page.Imports);
}

/// <summary>
/// The page of a method of a gRPC service as JSON (FR-101, FR-103, FR-105): the API and its version, the method, what Foundry could read of
/// it, its detail (<c>null</c> unless it is read) and its address in the console of Microcks.
/// </summary>
internal sealed record GrpcMethodView(string Api, string Version, string Method, GrpcReading Reading, GrpcMethodDetailViewModel? Detail, string? MicrocksUrl)
{
    public static GrpcMethodView Of(GrpcMethodViewModel page) =>
        new(page.Api.Name.Value, page.Api.Version.Value, page.Method, page.Reading, page.Detail, page.MicrocksUrl);
}
