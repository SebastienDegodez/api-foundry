using System.Text.Json.Serialization;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Where Microcks answers: its console and its mocks as the browser reaches them, and the mocks of the gRPC services; each none when Foundry does not know it.</summary>
public sealed record MicrocksAddresses(Uri? Console, GrpcMockAddress? Grpc);

/// <summary>
/// The mock of a method of a gRPC service as the last pass kept it (FR-104, FR-105): how it chooses its answer, the fields it compares, none when it
/// compares none, the examples Microcks holds, and how many Foundry left out. Without any, it has nothing to answer.
/// </summary>
public sealed record GrpcMockViewModel(GrpcDispatch Dispatch, IReadOnlyList<string> Compared, IReadOnlyList<GrpcExampleViewModel> Examples, int LeftOut)
{
    /// <summary>None when the last pass kept no mock of this method.</summary>
    internal static GrpcMockViewModel? Of(CatalogueEntry entry, string method, CatalogueGrpc? kept, MicrocksAddresses microcks)
    {
        if (kept?.Mocks?.FirstOrDefault(mock => mock.Method == method) is not { } held)
        {
            return null;
        }

        var (api, key) = (entry.Api.Identity, new OperationKey(method));
        var path = new GrpcServiceName(api.Name.Value).PathOf(method);
        var console = microcks.Console is { } address ? MicrocksPage.Of(address, api, key) : null;
        return new(
            held.ToDispatch(),
            held.Compared ?? [],
            [.. held.Examples.Select(example => GrpcExampleViewModel.Of(example) with
            {
                ReadableByAgents = entry.Examples.AreReadableByAgents(new ExampleOfOperation(key, example.Name), otherwise: false),
                Command = example.ToCall().CommandTo(microcks.Grpc, path),
                Reviewed = entry.Examples.HasReviewed(new ExampleOfOperation(key, example.Name)),
                MicrocksUrl = console?.Showing(example.Name).Value,
            })],
            held.LeftOut);
    }

    /// <summary>Whether the mock holds an example to answer with, shown or left out.</summary>
    internal bool Answers() => Examples.Count + LeftOut > 0;
}

/// <summary>
/// An example of a method of a gRPC service: its name, its message and its response as Microcks holds them, the gRPC status of this response, which
/// is then the text of the error, none for a success, what the mock answers to this very message, and the name of the example it gives instead,
/// none unless it is another.
/// </summary>
public sealed record GrpcExampleViewModel(string Name, string Request, string Response, string? Error, GrpcAnswered Answered, string? Given)
{
    /// <summary>Its call as a command; none when the mock does not answer it with this example.</summary>
    public string? Command { get; init; }

    /// <summary>Whether a person reviewed it in Foundry before it was delivered.</summary>
    public bool Reviewed { get; init; }

    /// <summary>Its address in the console of Microcks; none when Foundry knows none.</summary>
    public string? MicrocksUrl { get; init; }

    /// <summary>
    /// Whether an agent may read its message and its response (NFR-02): as the domain decides it for an example delivered through Foundry; never for any
    /// other, whose origin Foundry does not know, since a <c>.proto</c> file gives no example. The Markdown follows it; the page, read by a person, does not carry it.
    /// </summary>
    [JsonIgnore]
    public bool ReadableByAgents { get; init; }

    internal static GrpcExampleViewModel Of(CatalogueGrpcExample example) =>
        new(example.Name, example.Request, example.Response, example.Error, example.ToCall().Answered, example.Given);
}

/// <summary>The address of the gRPC mocks: the host and the port, and whether its calls are encrypted.</summary>
public sealed record GrpcMockAddressViewModel(string Address, bool Tls)
{
    internal static GrpcMockAddressViewModel? Of(GrpcMockAddress? address) => address is null ? null : new(address.Value, address.IsEncrypted);
}
