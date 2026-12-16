using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The request of an example Microcks imported (FR-104, EP-001-S08): its operation and its name, the verb, the path resolved
/// with the path parameters of the example, under the address of the mock, the query string (empty when it has none), the
/// body as text (none when it has none) and the headers the example declares.
/// </summary>
public sealed record ImportedExampleRequest(OperationKey Operation, string Example, string Method, string Path, string Query, string? Body)
{
    /// <summary>The headers the example declares, by name; none by default.</summary>
    public IReadOnlyDictionary<string, string> Headers { get; init; } = new Dictionary<string, string>();

    /// <summary>The request of this example, as the catalogue keeps it.</summary>
    public static ImportedExampleRequest Of(ExampleOfOperation example, ExampleRequest request) =>
        new(example.Operation, example.Name, request.Target.Method, request.Target.Address.Path, request.Target.Address.Query, request.Message.Body)
        {
            Headers = request.Message.Headers.DistinctBy(header => header.Name, StringComparer.Ordinal).ToDictionary(header => header.Name, header => header.Value, StringComparer.Ordinal),
        };

    /// <summary>This request as the catalogue keeps it, by its example.</summary>
    public RequestOfExample OfExample() => new(
        new ExampleOfOperation(Operation, Example),
        new ExampleRequest(
            new ExampleTarget(Method, new RequestAddress(Path, Query)),
            new ExampleMessage([.. Headers.Select(header => new RequestHeader(header.Key, header.Value))], Body)));
}
